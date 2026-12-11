#Requires -Version 7
<#
.SYNOPSIS
    Builds and starts the app locally, or publishes it and compiles the per-user installer.

.DESCRIPTION
    Default: builds the Recorder and the app, starts the Recorder unless this session already runs one, then
    opens the app. Both run through the signed dotnet host, so Smart App Control never meets an unsigned
    executable during development. On the person's own data folder it starts nothing while the build's schema is
    newer than the own wtt.db's (read-only, PRAGMA user_version): migrations are forward-only, and the installed app
    would refuse the migrated file. -Trial or -Data try such a build.

    -Publish publishes the app and the Recorder self-contained for win-x64 into one folder.
    -Installer also compiles installer\wtt.iss with Inno Setup into artifacts\installer\wtt-setup.exe.
    -Install, with -Installer, then runs that installer for this user over the installed app: the deliberate
    exception to the guard above. Before the installer's window opens it says whether this build's Recorder will
    convert the own data file to a newer schema — for good: the version installed before cannot open it afterwards —
    and Cancel in the installer's window leaves everything as it is. A per-machine installation is left alone.

    -Trial tries this build on a copy of the person's own data: it takes a consistent copy of
    %LocalAppData%\WorkTimeTracker\wtt.db with SQLite's own backup (the file opened read-only, never copied
    as a file) into a new folder under %TEMP%\wtt-trial, writes the synthetic calendar file «Ferien 2027.ics»
    there through wtt-cli calendar on a scratch data file of its own (concept 005, AC-1.7's plan), and starts
    the Recorder and the app on that folder. The Recorder migrates the copy; the real file stays as it is.

.EXAMPLE
    pwsh tools/run.ps1
.EXAMPLE
    pwsh tools/run.ps1 -Data $env:TEMP\wtt-try        # a Recorder started here and the app keep their data in another folder
.EXAMPLE
    pwsh tools/run.ps1 -Trial                         # this build on a copy of your own data, beside a synthetic calendar file
.EXAMPLE
    pwsh tools/run.ps1 -Installer -Version 0.2.0
.EXAMPLE
    pwsh tools/run.ps1 -Installer -SkipPublish -PublishDir C:\somewhere\published
.EXAMPLE
    pwsh tools/run.ps1 -Installer -Install -Version 0.8.0   # build 0.8.0 and install it over the installed app
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Debug',
    [string] $Data,
    [switch] $Publish,
    [switch] $Installer,
    [switch] $SkipPublish,
    [string] $Version = '0.0.0',
    [string] $PublishDir,
    [switch] $Trial,
    [switch] $Install
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $root 'src/Wtt.App/Wtt.App.csproj'
$recorderProject = Join-Path $root 'src/Wtt.Recorder/Wtt.Recorder.csproj'
$cliProject = Join-Path $root 'src/Wtt.Cli/Wtt.Cli.csproj'
$output = "bin/$Configuration/net10.0-windows"
if (-not $PublishDir) { $PublishDir = Join-Path $root 'artifacts/publish' }

function Invoke-Native {
    param([string] $Name, [scriptblock] $Command)
    Write-Host "==> $Name" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Name failed (exit code $LASTEXITCODE)" }
}

function Assert-RecorderProject {
    if (-not (Test-Path $recorderProject)) { throw "The Recorder project is missing: $recorderProject" }
}

# The Recorder's single-instance mutex, as Wtt.Infrastructure.DataFolder names it: the shared name for the
# person's own data folder, a name of its own for any other (the first 16 hex digits of the SHA-256 of the
# full path, without a trailing separator, upper-cased, in UTF-8).
$ownDataFolder = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'WorkTimeTracker'

function Get-NormalizedPath {
    param([string] $Path)
    [System.IO.Path]::GetFullPath($Path).TrimEnd('\', '/').ToUpperInvariant()
}

# No folder means the person's own, as the programs read --data.
function Test-OwnDataFolder {
    param([string] $DataFolder)
    -not $DataFolder -or (Get-NormalizedPath $DataFolder) -eq (Get-NormalizedPath $ownDataFolder)
}

function Get-RecorderMutexName {
    param([string] $DataFolder)
    $base = 'Local\WorkTimeTracker.Recorder'
    if (Test-OwnDataFolder $DataFolder) { return $base }
    $hash = [System.Security.Cryptography.SHA256]::HashData([System.Text.Encoding]::UTF8.GetBytes((Get-NormalizedPath $DataFolder)))
    return "$base.$([Convert]::ToHexString($hash).Substring(0, 16))"
}

function Test-RecorderRunning {
    param([string] $DataFolder)
    $mutex = $null
    try {
        if ([System.Threading.Mutex]::TryOpenExisting((Get-RecorderMutexName $DataFolder), [ref] $mutex)) { $mutex.Dispose(); return $true }
        return $false
    }
    catch [System.UnauthorizedAccessException] { return $true }
}

function Find-InnoCompiler {
    $candidates = @(
        (Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue)?.Source
        (Join-Path $env:LOCALAPPDATA 'Programs/Inno Setup 6/ISCC.exe')
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe')
        (Join-Path $env:ProgramFiles 'Inno Setup 6/ISCC.exe')
    )
    $found = $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
    if (-not $found) {
        throw 'Inno Setup 6 is not installed. Per user, without admin rights: winget install --id JRSoftware.InnoSetup --scope user'
    }
    return $found
}

function Publish-Programs {
    Assert-RecorderProject
    if (Test-Path $PublishDir) { Remove-Item $PublishDir -Recurse -Force }
    foreach ($project in $appProject, $recorderProject) {
        Invoke-Native "Publish $(Split-Path -LeafBase $project)" {
            dotnet publish $project --configuration Release --runtime win-x64 --self-contained true `
                -p:Version=$Version --output $PublishDir --nologo
        }
    }
}

$installerFolder = Join-Path $root 'artifacts/installer'
$installerFile = Join-Path $installerFolder 'wtt-setup.exe'

function Build-Installer {
    $compiler = Find-InnoCompiler
    $script = Join-Path $root 'installer/wtt.iss'
    Invoke-Native 'Compile installer' {
        & $compiler /Qp "/DPublishDir=$((Resolve-Path $PublishDir).Path)" "/DAppVersion=$Version" "/DOutputDir=$installerFolder" $script
    }
    Write-Host "Installer: $installerFile" -ForegroundColor Green
}

# The installer's own entry in Windows' installed apps (installer\wtt.iss: AppId plus Inno Setup's _is1), per user
# in HKCU and per machine in HKLM; its DisplayVersion is the AppVersion it was built with.
$uninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{1D5BCBB4-EF22-42AE-B744-B03AA9CF1ACF}_is1'

function Get-InstalledVersion {
    param([Microsoft.Win32.RegistryKey] $Hive)
    $key = $Hive.OpenSubKey($uninstallKey)
    if (-not $key) { return $null }
    try { return [string] $key.GetValue('DisplayVersion') }
    finally { $key.Dispose() }
}

# Says, before anything changes, what this build's Recorder will do to the own data file: migrations are forward-only.
function Write-DataFileNotice {
    param([string] $InstalledVersion)
    $ownDataFile = Join-Path $ownDataFolder 'wtt.db'
    if (-not (Test-Path -LiteralPath $ownDataFile -PathType Leaf)) {
        Write-Host "There is no data file yet; the Recorder starts one: $ownDataFile"
        return
    }

    $binaries = (Resolve-Path $PublishDir).Path
    $buildSchema = Get-BuildSchemaVersion -Binaries $binaries
    $fileSchema = Get-SchemaVersion -Path $ownDataFile -Binaries $binaries
    if ($fileSchema -eq $buildSchema) {
        Write-Host "Your data file has schema $fileSchema, as $Version expects: its format stays as it is."
        return
    }

    if ($fileSchema -gt $buildSchema) {
        Write-Host @"

$Version cannot open your data file: it has schema $fileSchema, newer than the schema $buildSchema this build knows.
Once installed, its Recorder and app refuse the file as newer, until a version that knows schema $fileSchema is
installed again. To keep everything as it is, choose Cancel in the installer's window.
    $ownDataFile

"@ -ForegroundColor Yellow
        return
    }

    $before = if ($InstalledVersion) { $InstalledVersion } else { 'the version installed before' }
    Write-Host @"

Your data file will be converted to the new format for good. Once the installer has started the $Version
Recorder, it moves the file from schema $fileSchema to schema $buildSchema within a minute, and $before cannot open
it afterwards: going back would mean an empty data file.
To keep everything as it is, choose Cancel in the installer's window.
    $ownDataFile

"@ -ForegroundColor Yellow
}

# Runs the built installer for this user over the installed app and waits for it; the installer stops the Recorder and
# the app, replaces the programs and starts the new Recorder, which migrates the data file.
function Install-Built {
    if (-not (Test-Path -LiteralPath $installerFile -PathType Leaf)) { throw "There is no installer to run: $installerFile" }
    $installed = Get-InstalledVersion ([Microsoft.Win32.Registry]::CurrentUser)
    if (-not $installed -and (Get-InstalledVersion ([Microsoft.Win32.Registry]::LocalMachine))) {
        throw 'Work Time Tracker is installed for all users (the per-machine fallback); -Install updates only an installation for this user. Nothing was started.'
    }

    $over = if ($installed) { "over the installed $installed" } else { '(no installed version found)' }
    Write-Host "==> Install $Version for this user $over" -ForegroundColor Cyan
    Write-DataFileNotice -InstalledVersion $installed
    # Start-Process -Wait would also wait for every process setup starts, the new Recorder among them, which runs until
    # sign-out; setup itself returns once its setup.tmp ends, with that exit code. Reading Handle keeps ExitCode readable.
    $setup = Start-Process -FilePath $installerFile -ArgumentList '/CURRENTUSER' -PassThru
    $null = $setup.Handle
    $setup.WaitForExit()
    if ($setup.ExitCode -eq 2) {
        Write-Host 'Cancelled before installing: the installed app and your data file are as they were.'
        return
    }

    if ($setup.ExitCode -ne 0) {
        throw "The installer ended with exit code $($setup.ExitCode) (Inno Setup's codes); its log is in %TEMP%\Setup Log *.txt."
    }

    Write-Host "Installed: Work Time Tracker $Version, for this user. Its Recorder runs and keeps the data file up to date." -ForegroundColor Green
}

function Build-Locally {
    Assert-RecorderProject
    Invoke-Native 'Build Recorder' { dotnet build $recorderProject --configuration $Configuration --nologo }
    Invoke-Native 'Build app' { dotnet build $appProject --configuration $Configuration --nologo }
}

# Starts the Recorder, unless one runs for the folder, and the app; no folder means the person's own.
function Start-Programs {
    param([string] $DataPath)
    $dataFolder = if ($DataPath) { "`"$DataPath`"" }
    if (Test-RecorderRunning $DataPath) {
        Write-Host 'The Recorder already runs in this session for this data folder.'
    }
    else {
        $recorder = @("`"$(Join-Path $root "src/Wtt.Recorder/$output/wtt-recorder.dll")`"")
        if ($dataFolder) { $recorder += '--data', $dataFolder }
        Start-Process dotnet -ArgumentList $recorder -WindowStyle Hidden
        Write-Host 'Recorder started.'
    }

    $app = @("`"$(Join-Path $root "src/Wtt.App/$output/wtt.dll")`"")
    if ($dataFolder) { $app += '--data', $dataFolder }
    Start-Process dotnet -ArgumentList $app
    Write-Host 'App started.'
}

function Start-Locally {
    $dataPath = if ($Data) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Data) }
    Build-Locally
    if (Test-OwnDataFolder $dataPath) { Assert-OwnDataFileCurrent -Binaries (Join-Path $root "src/Wtt.App/$output") }
    Start-Programs $dataPath
}

# Migrations are forward-only: a build whose schema is newer than the own data file's would migrate it for good, and
# the installed app would refuse it from then on. The own file is opened read-only; a newer build waits for -Trial.
function Assert-OwnDataFileCurrent {
    param([string] $Binaries)
    $ownDataFile = Join-Path $ownDataFolder 'wtt.db'
    if (-not (Test-Path -LiteralPath $ownDataFile -PathType Leaf)) { return }
    $buildSchema = Get-BuildSchemaVersion -Binaries $Binaries
    $fileSchema = Get-SchemaVersion -Path $ownDataFile -Binaries $Binaries
    if ($fileSchema -lt $buildSchema) {
        throw "Your own data file has schema $fileSchema; this build would migrate it to $buildSchema for good, and the installed app could no longer open it. Try this build on a copy with -Trial, or on another folder with -Data <folder>. Nothing was started: $ownDataFile"
    }
}

function Get-BuildSchemaVersion {
    param([string] $Binaries)
    $infrastructure = [System.Reflection.Assembly]::LoadFrom((Join-Path $Binaries 'Wtt.Infrastructure.dll'))
    $latest = $infrastructure.GetType('Wtt.Infrastructure.Storage.Migrations', $true)?.GetProperty('Latest', [System.Reflection.BindingFlags] 'Public, NonPublic, Static')
    if (-not $latest) { throw 'This build names no schema version (Wtt.Infrastructure.Storage.Migrations.Latest); the own data file stays untouched.' }
    return [int] $latest.GetValue($null)
}

function Get-SchemaVersion {
    param([string] $Path, [string] $Binaries)
    $connection = New-SqliteConnection -Path $Path -Mode ReadOnly -Binaries $Binaries
    try {
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = 'PRAGMA user_version;'
        return [int] $command.ExecuteScalar()
    }
    finally {
        $connection.Dispose()
    }
}

# Zurich's public holidays of 2027 in OpenHolidays' answer shape — synthetic, as the rule tests' fixture lists them.
$zurich2027Answer = @'
[
  {"id":"1","startDate":"2027-01-01","endDate":"2027-01-01","type":"Public","name":[{"language":"DE","text":"Neujahrstag"}],"temporalScope":"FullDay","nationwide":true},
  {"id":"2","startDate":"2027-01-02","endDate":"2027-01-02","type":"Optional","name":[{"language":"DE","text":"Berchtoldstag"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]},
  {"id":"3","startDate":"2027-03-26","endDate":"2027-03-26","type":"Public","name":[{"language":"DE","text":"Karfreitag"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]},
  {"id":"4","startDate":"2027-03-29","endDate":"2027-03-29","type":"Public","name":[{"language":"DE","text":"Ostermontag"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]},
  {"id":"5","startDate":"2027-04-19","endDate":"2027-04-19","type":"Optional","name":[{"language":"DE","text":"Sechseläuten"}],"temporalScope":"HalfDay","nationwide":false,"subdivisions":[{"code":"CH-ZH-ZH"}]},
  {"id":"6","startDate":"2027-05-01","endDate":"2027-05-01","type":"Public","name":[{"language":"DE","text":"Tag der Arbeit"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]},
  {"id":"7","startDate":"2027-05-06","endDate":"2027-05-06","type":"Public","name":[{"language":"DE","text":"Auffahrt"}],"temporalScope":"FullDay","nationwide":true},
  {"id":"8","startDate":"2027-05-17","endDate":"2027-05-17","type":"Public","name":[{"language":"DE","text":"Pfingstmontag"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]},
  {"id":"9","startDate":"2027-08-01","endDate":"2027-08-01","type":"Public","name":[{"language":"DE","text":"Bundesfeiertag"}],"temporalScope":"FullDay","nationwide":true},
  {"id":"10","startDate":"2027-09-13","endDate":"2027-09-13","type":"Optional","name":[{"language":"DE","text":"Knabenschiessen"}],"temporalScope":"HalfDay","nationwide":false,"subdivisions":[{"code":"CH-ZH-ZH"}]},
  {"id":"11","startDate":"2027-09-19","endDate":"2027-09-19","type":"Public","name":[{"language":"DE","text":"Bettag"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]},
  {"id":"12","startDate":"2027-12-25","endDate":"2027-12-25","type":"Public","name":[{"language":"DE","text":"Weihnachten"}],"temporalScope":"FullDay","nationwide":true},
  {"id":"13","startDate":"2027-12-26","endDate":"2027-12-26","type":"Public","name":[{"language":"DE","text":"Stephanstag"}],"temporalScope":"FullDay","nationwide":false,"subdivisions":[{"code":"CH-ZH"}]}
]
'@

function Assert-OutsideRepository {
    param([string] $Path)
    $inside = [System.IO.Path]::GetFullPath($Path).StartsWith(
        [System.IO.Path]::GetFullPath($root).TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase)
    if ($inside) { throw "A trial folder must lie outside the repository: $Path" }
}

# Microsoft.Data.Sqlite as the built programs ship it, loaded from the given build output into this process.
function New-SqliteConnection {
    param([string] $Path, [ValidateSet('ReadOnly', 'ReadWriteCreate')] [string] $Mode, [string] $Binaries)
    if (-not ('Microsoft.Data.Sqlite.SqliteConnection' -as [type])) {
        $architecture = switch ([System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture) {
            'Arm64' { 'win-arm64' }
            'X86' { 'win-x86' }
            default { 'win-x64' }
        }
        # A build folder keeps the native library per runtime; a publish for one runtime puts it beside the programs.
        $native = Join-Path $Binaries "runtimes/$architecture/native/e_sqlite3.dll"
        if (-not (Test-Path -LiteralPath $native -PathType Leaf)) { $native = Join-Path $Binaries 'e_sqlite3.dll' }
        [void][System.Runtime.InteropServices.NativeLibrary]::Load($native)
        foreach ($assembly in 'SQLitePCLRaw.core', 'SQLitePCLRaw.provider.e_sqlite3', 'SQLitePCLRaw.batteries_v2', 'Microsoft.Data.Sqlite') {
            Add-Type -Path (Join-Path $Binaries "$assembly.dll")
        }
    }
    # PowerShell sets a connection-string builder's properties as dictionary keys: the keywords themselves, then.
    $builder = [Microsoft.Data.Sqlite.SqliteConnectionStringBuilder]::new()
    $builder['Data Source'] = $Path
    $builder['Mode'] = [Microsoft.Data.Sqlite.SqliteOpenMode] $Mode
    $builder['Pooling'] = $false
    $builder['Default Timeout'] = 30
    [Microsoft.Data.Sqlite.SqliteConnection]::new($builder.ToString())
}

# SQLite's online backup: one consistent copy even while a Recorder writes, the source opened read-only.
function Backup-DataFile {
    param([string] $From, [string] $To, [string] $Binaries)
    $source = New-SqliteConnection -Path $From -Mode ReadOnly -Binaries $Binaries
    $copy = New-SqliteConnection -Path $To -Mode ReadWriteCreate -Binaries $Binaries
    try {
        $source.Open()
        $copy.Open()
        $source.BackupDatabase($copy)
    }
    finally {
        $copy.Dispose()
        $source.Dispose()
    }
}

# AC-1.7's plan on a scratch data file of its own, never on the copy of real data, written as «Ferien 2027.ics».
function Write-TrialCalendar {
    param([string] $Folder, [string] $Cli)
    $scratch = Join-Path $env:TEMP "wtt-trial/calendar-$([Guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $scratch | Out-Null
    try {
        $answer = Join-Path $scratch 'zh2027.json'
        $scratchDb = Join-Path $scratch 'calendar.db'
        $calendarFile = Join-Path $Folder 'Ferien 2027.ics'
        Set-Content -LiteralPath $answer -Value $zurich2027Answer -Encoding utf8NoBOM
        Invoke-Native 'Store synthetic ZH 2027 public holidays' {
            dotnet $Cli import-holidays $answer --canton ZH --year 2027 --db $scratchDb
        }
        Invoke-Native 'Book the calendar file''s plan' {
            dotnet $Cli plan --db $scratchDb --year 2027 --today 2027-01-04 --pensum 100 --canton ZH `
                --drag 2027-03-30..2027-04-02 --click 2027-04-05 --tick 2027-04-19:half --click 2027-04-19 `
                --click 2027-05-05 --click 2027-05-07
        }
        Invoke-Native 'Write Ferien 2027.ics' {
            dotnet $Cli calendar --db $scratchDb --year 2027 --today 2027-01-04 --out $calendarFile
        }
    }
    finally {
        Remove-Item -LiteralPath $scratch -Recurse -Force -ErrorAction SilentlyContinue
    }
}

function Start-Trial {
    if ($Data -or $Publish -or $Installer -or $Install) { throw '-Trial chooses its own data folder; it cannot be combined with -Data, -Publish, -Installer or -Install.' }
    $ownDataFile = Join-Path $ownDataFolder 'wtt.db'
    if (-not (Test-Path -LiteralPath $ownDataFile -PathType Leaf)) { throw "There is no data file to try: $ownDataFile" }
    $trialFolder = Join-Path $env:TEMP "wtt-trial/$(Get-Date -Format 'yyyyMMdd-HHmmss')"
    Assert-OutsideRepository $trialFolder

    Build-Locally
    Invoke-Native 'Build wtt-cli' { dotnet build $cliProject --configuration $Configuration --nologo }
    $cliOutput = Join-Path $root "src/Wtt.Cli/$output"

    New-Item -ItemType Directory -Path $trialFolder | Out-Null
    Write-Host "==> Copy the data file with SQLite's backup into $trialFolder" -ForegroundColor Cyan
    Backup-DataFile -From $ownDataFile -To (Join-Path $trialFolder 'wtt.db') -Binaries $cliOutput
    Write-TrialCalendar -Folder $trialFolder -Cli (Join-Path $cliOutput 'wtt-cli.dll')

    Start-Programs $trialFolder
    Write-Host "Trial folder: $trialFolder — the data file copy, «Ferien 2027.ics» to import into Outlook." -ForegroundColor Green
    Write-Host "Your own data file was only read: $ownDataFile"
}

if ($Trial) {
    Start-Trial
}
elseif ($Install -and (-not $Installer -or $Data -or $Version -eq '0.0.0')) {
    throw '-Install runs the installer -Installer builds, over the installed app and its own data folder: use -Installer -Install -Version <major.minor.patch>, without -Data.'
}
elseif ($Publish -or $Installer) {
    if (-not $SkipPublish) { Publish-Programs }
    if ($Installer) { Build-Installer }
    if ($Install) { Install-Built }
}
else {
    Start-Locally
}
