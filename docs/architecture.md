# Work Time Tracker — Architecture

**Version:** v1.0.0 · **As of:** v0.7.0 — 001-foundation, 002-holiday-planner and 003-today-and-week merged, 2026-12-07

What runs today, as a map. The reasons live in the decisions ([Decisions in force](#decisions-in-force)), the rules
and the planned detail in the three concepts under [`features/`](features/), the why in [`vision.md`](vision.md).

## Use cases

| UC | Actor | Goal | Defined in |
|----|-------|------|------------|
| UC-001 | Person | Install with winget, open once, optionally adjust lunch window and break tiers | 001 |
| UC-002 | Recorder | Record the person's use without any action, across restarts and standby | 001 |
| UC-003 | Recorder | Rebuild days from Windows history on first start and after recording gaps | 001 |
| UC-004 | Person | Read off a day or the week for the timesheet: seven timelines with each day's figures, stepped by keyboard | 001, 003 |
| UC-005 | Person | Change the lunch window or the break tiers | 001 |
| UC-006 | Person | Plan the year: drag, click, undo the last change, read the counts | 002 |
| UC-007 | Person | Set up «Mein Jahr»: Pensum, free weekdays, yearly days, canton, granted optional public holidays | 002 |
| UC-008 | App | Load the canton's public holidays of a year once; keep working without them | 002 |
| UC-009 | Person | Read the week with each day's holiday marks | 002 |
| UC-010 | Person | Glance at today while it runs | 003 |
| UC-011 | Person | Start the app again: the open window comes forward, or reopens where it was left | 003 |

The business rules are BR-001…BR-012 ([001 concept §1](features/001-foundation/concept.md)) for workdays and
BR-013…BR-020 ([002 concept §1](features/002-holiday-planner/concept.md)) for the holiday plan; 003 adds none.

## Static architecture

### System in context

```mermaid
flowchart LR
  person([Person])
  subgraph laptop["Windows 11 laptop — one user's profile"]
    windows["Windows: session and power notifications, last input, event logs"]
    setup["Installer wtt-setup.exe — per user"]
    rec["Recorder wtt-recorder.exe — headless"]
    app["App wtt.exe — Windows Forms + WebView2"]
    folder[("Data folder in LocalAppData")]
  end
  oh["openholidaysapi.org"]
  ms["Microsoft — the WebView2 runtime's own checks"]
  gh["GitHub Releases — winget package submitted per release"]
  person -->|reads days and weeks, plans the year| app
  windows -->|live signals and history| rec
  rec -->|facts, coverage| folder
  app -->|reads facts, writes settings and plan| folder
  app -.->|starts it, checks its mutex| rec
  app -->|one GET per canton and year| oh
  app -.->|runtime update, time, configuration| ms
  gh -->|installer| setup
  setup -->|program, Run value, starts it| rec
  setup -->|program, Start-menu shortcut| app
```

Two programs run for the person. The **Recorder** starts at every sign-in from the per-user `Run` value, turns what
Windows signals into facts and imports Windows' event-log history; it knows nothing about days and never connects to
the network. The **App** is the one window: it derives every day, week and holiday count from the stored facts and the
person's inputs, and shows them in a web UI. The two meet only in the data folder; beyond it the App starts a stopped
Recorder and reads whether this session's Recorder holds its mutex. The developer CLI `wtt-cli` composes the same
libraries on a data file of its own and is not installed.

### Components and dependency view

```mermaid
flowchart TB
  subgraph hosts["Hosts — compose the layers below"]
    App["Wtt.App — wtt.exe: window, WebView2, bridge, instance lock"]
    Rec["Wtt.Recorder — wtt-recorder.exe: signals, heartbeat, imports"]
    Cli["Wtt.Cli — wtt-cli.exe: developer tool"]
  end
  BT["Wtt.BridgeTypes — build time only"]
  UI["src/ui — Preact + TypeScript, bundled into wwwroot"]
  subgraph adapters["Adapters — implement Application's ports, never reference each other"]
    Infra["Wtt.Infrastructure — SQLite store, event-log reader, Win32 signals, error log"]
    PH["Wtt.PublicHolidays — OpenHolidays adapter, the only System.Net"]
  end
  Appl["Wtt.Application — queries, history import, live recording, planner, public-holiday loads, ports"]
  Dom["Wtt.Domain — facts, presence, workdays, lunch rules, planning rules"]
  App --> Infra & PH
  Cli --> Infra & PH
  Rec --> Infra
  BT --> App
  Infra --> Appl
  PH --> Appl
  Appl --> Dom
  BT -.->|writes contract.ts| UI
  UI -.->|bridge messages| App
```

Solid arrows are project references; dashed ones the build step and the bridge. `tests/Wtt.Architecture.Tests` enforces the view, each check first proven on a
violating sample: the allowed references per project (the Recorder never references `Wtt.PublicHolidays`, BridgeTypes
only the App); Domain and Application use no namespace beyond a short allow-list — no files, streams, network,
registry, interop, Windows, environment or machine clock — with Application admitting only `CancellationToken` and
`Lock`; and no project but `Wtt.PublicHolidays` uses `System.Net`. Domain, Application and `Wtt.PublicHolidays`
target `net10.0`; the rest `net10.0-windows`.

What the structure keeps:

- **Facts are stored, days are derived.** The Recorder and the importers store facts without judging them; every day,
  week, day status and count is computed on read by the domain (ADR-004, ADR-008).
- **Time comes from an injected `TimeProvider`.** A fact keeps the UTC offset in force when it happened and belongs to
  the local date at that offset. The App drops the cached time zone when Windows announces a time or zone change; the
  Recorder reads the zone in force at each import.
- **The UI computes nothing.** The host sends minutes after the day's midnight at the fact's offset (1440 = 24:00),
  dates, navigation, the clock of the timelines and every flag; the UI places and formats them with its locale (ADR-006,
  ADR-009, ADR-010).

### Domain model

```mermaid
classDiagram
  direction LR
  class ActivityFact {
    <<stored, append-only>>
    at with its UTC offset
    kind, source, sourceKey, detail
  }
  class CoverageSpan {
    <<stored>>
    from, to
  }
  class LunchRule {
    <<stored, applies from a date>>
    window, tiers
  }
  class PresenceTimeline {
    <<derived>>
    uses, pauses, wakes of Windows alone
  }
  class Workday {
    <<derived>>
    blocks, night, lunch and evening pause
    attendance, break, total, precision
  }
  class WorkWeek {
    <<derived>>
    monday, 7 days, total
  }
  class PlanSettings {
    <<stored, applies from 1 January>>
    pensum, weekday shares, yearly days, canton
  }
  class HolidayPlan {
    <<stored>>
    bookings per date, ticks
  }
  class PublicHolidayYear {
    <<stored, replaced whole>>
    canton, year, entries, source, loadedAt
  }
  class DayStatus {
    <<derived>>
    kind, work share, booking, counted, bridge
  }
  class YearLedger {
    <<derived>>
    yearly, taken, planned, left
  }
  ActivityFact "*" --> PresenceTimeline : built into
  CoverageSpan "*" --> PresenceTimeline : live wins inside
  PresenceTimeline --> Workday : per local date
  LunchRule --> Workday : rule in force
  WorkWeek o-- "7" Workday
  PlanSettings "*" --> DayStatus : in force on the date
  PublicHolidayYear "*" --> DayStatus : canton in force
  HolidayPlan --> DayStatus
  DayStatus "*" --> YearLedger : one year
```

Fact kinds and sources: `Wtt.Domain/Facts`. Shapes, value types and invariants: 001 concept §3 (facts to
weeks), 002 concept §3 (planning). A day's marks never change its times; the week's timelines are `Workday`'s own spans
(003 concept §3).

### Solution structure

```text
src/Wtt.Domain/           facts → presence → workday → week; planning rules (net10.0)
src/Wtt.Application/      queries, history import and catch-up, live recording, holiday planner, public-holiday loads, reports; ports (net10.0)
src/Wtt.Infrastructure/   SQLite store and migrations, event-log history reader, live session/power/input signals, error log, data folder
src/Wtt.PublicHolidays/   OpenHolidays adapter and its file source for wtt-cli (net10.0)
src/Wtt.Recorder/         headless per-user process: signal window, one worker for signals and heartbeat, one for imports
src/Wtt.App/              Windows Forms host: WebView2 lockdown, bridge (Bridge/), instance lock and placement (Windowing/)
src/Wtt.Cli/              wtt-cli: weeks, start-test, import-xml, holidays, import-holidays, plan
src/Wtt.BridgeTypes/      build time: writes the bridge's TypeScript declarations into src/ui
src/ui/                   screens (week, day, planner, settings), locales (de-CH), bridge client; probes/
installer/                Inno Setup script, winget manifest templates
tests/                    Wtt.Rules.Tests (one test per business rule), Wtt.Architecture.Tests
tools/                    verify, hygiene, run, preconnect check, read-only laptop check, icon
```

## Behavior

### Recording and history

```mermaid
sequenceDiagram
  participant W as Windows
  participant R as Recorder
  participant D as wtt.db
  Note over R: started by the Run key at sign-in, by the installer or by the App — one per session and data folder
  R->>D: open, migrate forward-only to this build's schema
  R->>W: this session's sign-in time
  R->>D: coverage from the sign-in when started within 5 min of it, else from now
  R->>W: event logs since the history cursor (import worker)
  R->>D: facts of this user's own sessions, deduplicated by source key, and the cursor
  loop every minute
    R->>D: extend coverage
  end
  W->>R: lock, unlock, suspend, resume, sign-out, shutdown
  R->>W: last input and the idle timers in force
  R->>D: live fact with its end cause
  Note over R,D: a heartbeat or resume after a gap in coverage asks for another import, never more than one waiting
```

Inside the Recorder's coverage only live facts count, outside it history facts (BR-004); which facts make use, and where
a day starts, pauses and ends, is the domain's (BR-001…BR-012). History reads `Winlogon/Operational` 811 and from the
System log Kernel-General 12/13, Kernel-Power 42/107/506/507, Power-Troubleshooter 1, Winlogon 7001/7002, User32 1074
and EventLog 6008. At sign-out and shutdown the signal window waits up to 4 s for the last write.

### Reading today and the week

```mermaid
sequenceDiagram
  actor P as Person
  participant U as UI
  participant H as App host
  participant Q as Queries and domain
  participant L as Public-holiday loads
  participant D as wtt.db
  P->>U: opens the app, steps a week, or 30 s pass
  U->>H: week.get with the Monday shown, or none
  H->>Q: week and today at one clock reading
  Q->>D: facts, coverage, lunch rule in force per day
  Q-->>H: seven workdays, today's workday, now
  H->>L: need the canton-years of the week not yet stored
  H->>D: plan inputs, then the domain's day statuses as marks
  H-->>U: rows with place, segments, lunch and marks, today and now, one clock
  U-->>P: today's card above seven timelines on one clock
```

The UI asks and the host answers; it never pushes. The week, the day, the planner and the status line ask again every
30 s while the window is visible and whenever it is shown or focused; the settings ask once when opened. `status.get` says whether this session's Recorder holds its mutex and coverage
reached within 2 min. The day view (`day.get`), the planner (`planner.*`) and the settings (`lunchRule.*`) follow the
same path; a planner gesture goes to the domain and comes back with the request that reverses it (ADR-009).

### App start, one window, placement

```mermaid
sequenceDiagram
  actor P as Person
  participant N as New App process
  participant O as Open App holding the lock
  participant R as Recorder
  participant F as Data folder
  P->>N: starts wtt.exe
  N->>N: instance lock for this session and data folder
  alt lock held
    N->>O: come forward, acknowledged within 1 s
    O->>O: window restored and activated
    O->>R: started if stopped
    N-->>P: exits without a window
  else lock taken
    N->>R: started if stopped
    N->>F: wtt.db in the background — at this schema, else wait up to 30 s for a running Recorder, or migrate when none runs
    N->>F: window.json, read before the window first shows
    N-->>P: window where it was left, page on today
  end
  P->>N: closes the window
  N->>N: stops answering, writes window.json, releases the lock
```

A holder that does not acknowledge is closing: the new start tries for the lock in 0.5 s rounds for 10 s, then opens a
lone window at the first size that neither reads nor writes `window.json`. Where the lock's kernel objects cannot be
opened, the App runs on its own and keeps its placement (ADR-011). A data file that is newer, damaged, locked or fails
mid-session replaces the page with the host's message naming the error log; a missing WebView2 runtime or a crashed
page also replaces it with a host message, and the window stays so until the app is restarted.

### Public holidays of a canton and year

```mermaid
stateDiagram-v2
  [*] --> NoCanton: no canton in force
  [*] --> OutOfRange: not stored, outside last to next year
  [*] --> NotLoaded: canton chosen, year requestable
  NotLoaded --> Loading: need, unless failed in this run less than 1 h ago, or reload click
  Loading --> Loaded: valid answer stored whole, or failure with a year already stored
  Loading --> NotLoaded: failure, reason kept for this run
  Loaded --> Loading: reload click
```

Needs come from App start (today's year), the week and the planner showing a year, and a «Mein Jahr» save. Only the App
host requests, through `Wtt.PublicHolidays`; failures write their reason, never the answer, to the error log (ADR-007).

## Interfaces

### Bridge (UI ↔ App host)

| Message | Answers |
|---------|---------|
| `week.get { monday? }` | the ISO week, previous and next Monday, seven rows (figures, place, segments, lunch, marks), week total, today's row and now, the clock |
| `day.get { date }` | one day: start, end, work spans, pauses not worked with their role, Windows' own wakes, lunch and its basis, evening use, total |
| `status.get` | whether it records, and when it last recorded |
| `lunchRule.get`, `lunchRule.save` | the rule in force today, prefilled or saved, and the date it applies from |
| `planner.year.get`, `planner.preview`, `planner.drag`, `planner.click`, `planner.tick`, `planner.restore` | the year with its days and counts; an edit with what changed and the request that reverses it |
| `planner.settings.get`, `planner.settings.save`, `planner.reload`, `planner.layout.save` | «Mein Jahr» with its offered holidays, the load state, the layout |

`{ id, type, payload }` → `{ id, result }` or `{ id, error: { code } }`. Defined once in `Wtt.App/Bridge`
(`BridgeContract`: each type registered with its request record, result record and handler; one strict
`JsonSerializerOptions`); `Wtt.BridgeTypes` writes `src/ui/src/bridge/contract.ts` from it at every build, so a renamed
field or code fails the UI type check. Refusal codes: `RefusalCode` in `Wtt.App/Bridge/BridgeContract.cs`. Only messages
from the app's own origin are answered. Payload detail: 001 §5, 002 §5, 003 §5.

### Ports and service interfaces

| Port | Implemented by | Used by |
|------|----------------|---------|
| `IFactJournal`, `ICoverageLog` | Infrastructure (SQLite) | Recorder writes; wtt-cli writes facts to its own file (`weeks`, `import-xml`); App reads |
| `IHistoryCursorStore` | Infrastructure (SQLite) | Recorder, CLI |
| `ILunchRules`, `IPlanStore`, `IPublicHolidayStore` | Infrastructure (SQLite) | App, CLI |
| `IHistorySource` | Infrastructure (`EventLogHistorySource`: live logs, or an event-XML file for `wtt-cli import-xml`) | Recorder, CLI |
| `IDesktop` | Infrastructure (`WindowsDesktop`) | Recorder |
| `IErrorLog` | Infrastructure (`ErrorLog`) | all three hosts |
| `IPublicHolidaySource` | `Wtt.PublicHolidays` (`OpenHolidaysSource`; a file source for `wtt-cli import-holidays`) | App, CLI |
| `IPresenceBuilder`, `IWorkdayCalculator`, `IPlanRules` | Domain, pure | Application |
| `IHistoryCatchUp` | Application (`HistoryCatchUp`), queued by the Recorder (`QueuedCatchUp`) | `LiveRecorder` |
| `IWorkTimeQueries`, `IHolidayPlanner`, `IPublicHolidayLoads` | Application | App, wtt-cli |

Signatures: 001 §5, 002 §5, 003 §5.

### Outside boundaries

| Boundary | What crosses it |
|----------|-----------------|
| Windows → Recorder | session notifications (WTS), power broadcasts, `GetLastInputInfo`, idle timers, end-of-session messages to a hidden top-level window; the event logs above, read-only |
| App → OpenHolidays | `GET https://openholidaysapi.org/PublicHolidays?countryIsoCode=CH&subdivisionCode=CH-<canton>&validFrom=<year>-01-01&validTo=<year>-12-31`, `Accept: application/json` only; no redirect, no decompression, ≤ 256 KiB in ≤ 15 s; system proxy without credentials |
| Command line | `wtt --data <folder>`, `wtt-recorder --data <folder>`: another data folder, with its own mutexes |
| `wtt-cli` | `weeks`, `start-test`, `import-xml`, `holidays`, `import-holidays`, `plan` — `import-xml`, `import-holidays` and `plan` require `--db` and refuse a file in `%LocalAppData%\WorkTimeTracker` |

## Delivery and operations

### Data kept, and where

Everything lives in the person's non-roaming profile, readable by them only; no fact, setting or plan is ever pruned, and nothing is sent (NFR-001, NFR-002).

| Item | Where | Written by | Removed |
|------|-------|-----------|---------|
| Facts, coverage, history cursor, install date | `wtt.db` (SQLite, WAL, schema 2) | Recorder (wtt-cli on its own file); the install date by whichever program creates the file | at uninstall |
| Lunch rules, «Mein Jahr», bookings, ticks, layout, loaded public-holiday years | `wtt.db` | App | at uninstall |
| Window bounds and maximized flag | `window.json` beside `wtt.db` | App, at close | at uninstall |
| Errors only, each entry naming its program, capped at 1 MB | `errors.log` | App, Recorder, wtt-cli | at uninstall |
| WebView2 profile, its local crash dumps included | `WebView2\` | WebView2 runtime | at uninstall |
| CLI's own data file | `wtt-cli.db` | wtt-cli | at uninstall |

The folder is `%LocalAppData%\WorkTimeTracker` (`DataFolder`), or the one `--data` names. Outside it: the `Run` value
`WorkTimeTracker` (HKCU; HKLM in the per-machine fallback) and the Windows Error Reporting exclusions of both programs,
both set by the installer and removed by the uninstaller. Named kernel objects in the session's namespace —
`Local\WorkTimeTracker.Recorder`, `Local\WorkTimeTracker.App` with its hand-over events, `Local\WorkTimeTracker.ErrorLog`
— coordinate the processes; for any folder but the default, the first two carry a fingerprint of its path.

### Outside parties and network (NFR-001)

| Party | Who connects | When |
|-------|-------------|------|
| openholidaysapi.org | the App host only (and `wtt-cli holidays`, run by hand) | once per canton and year for last, this and next year when not stored; once per reload click; after a failure, at the next start or a need 1 h later |
| Microsoft | the WebView2 runtime | its own update, time and configuration checks (NFR-001) |
| GitHub Releases, winget | the person downloading `wtt-setup.exe`; winget for the package `Valem.WorkTimeTracker`, submitted from each release's manifest | install and upgrade; the app holds no update code |

Nothing else may connect: the Recorder makes no connection, the page's Content-Security-Policy is `default-src 'self'`,
navigation outside the virtual host `app.wtt.example` is cancelled, and network prediction is turned off in the
WebView2 profile before the runtime starts (ADR-006). In a Release build DevTools, the context menu, browser shortcut keys and
the `WEBVIEW2_*` environment overrides are off.

### Install, upgrade, uninstall

| Step | What happens |
|------|--------------|
| Install | `wtt-setup.exe` from the GitHub Release (`/VERYSILENT /CURRENTUSER`): no admin rights, `%LocalAppData%\Programs\WorkTimeTracker`, Start-menu shortcut, `Run` value, WER exclusions, Recorder started; an interactive install offers to open the app; the winget package `Valem.WorkTimeTracker` is submitted from each release's manifest |
| Per-machine fallback | `/ALLUSERS` with admin rights: Program Files, `Run` value under HKLM (ADR-002) |
| Upgrade | the installer stops this user's Recorder, replaces the program and its `wwwroot` whole, starts the new Recorder, which migrates the data file |
| Uninstall | stops App and Recorder, removes the program, the `Run` value, the WER exclusions and the data folder |

The installer is Inno Setup, self-contained `win-x64` publishes of App and Recorder, unsigned, Windows 11, x64 (Arm64 through emulation).

### Repository, pipeline and release

```mermaid
flowchart LR
  push["push or pull request"] --> verify["verify.yml — tools/verify.ps1 on windows-latest"]
  tag["tag v*.*.*"] --> build["release.yml — verify, App and Recorder publish, installer, CLI, SHA256SUMS"]
  build --> release["GitHub Release — wtt-setup.exe, wtt-cli.exe, SHA256SUMS.txt"]
  build --> manifest["winget manifest as a workflow artifact"]
  manifest --> pr["owner submits to microsoft/winget-pkgs"]
```

Public repository; packages pinned in `Directory.Packages.props` and exactly in `src/ui/package.json` with its lockfile
(registry pinned, install scripts off); Node in `src/ui/.nvmrc`. Started by hand, the release workflow is a dry run.
Before each tag, `tools/check-preconnect.ps1` runs by hand on a machine with the WebView2 runtime (ADR-005).

### Tests, configuration, observability

- **Verify** (`pwsh tools/verify.ps1`, CI on every push and pull request): .NET build with warnings as errors (it also
  bundles the UI and writes the bridge declarations) → 21 tests: one per business rule BR-001…BR-020 and the
  architecture test → UI type check with the locale probes → hygiene check of the public repository.
- **Everything else** is proven by live checks of the built programs, synthetic history and public-holiday answers
  replayed through the product's own importers (`wtt-cli import-xml`, `import-holidays`, `plan`); test fixtures are
  synthetic only.
- **Configuration:** none to set up. The locale is decided in one place (`AppLocale`: de-CH, the only one); texts and
  formats come from `src/ui/src/locale`, the host's few messages from `HostMessages.resx`. No secrets exist.
- **Observability:** the recording status line in the window; `errors.log` in the data folder; the host's own
  message, naming that log, in place of the page when the data file or the pages fail. Nothing is reported anywhere.
- **Power and load:** the Recorder holds no power request, so it never keeps the laptop awake (NFR-003); imports run on
  a worker of their own so the heartbeat never waits behind one.

## Decisions in force

| Key | Hint | Where |
|-----|------|-------|
| ADR-001 | .NET 10 + WinForms/WebView2 | [decisions/ADR-001-stack.md](decisions/ADR-001-stack.md) |
| ADR-002 | per-user installer, winget | [decisions/ADR-002-distribution.md](decisions/ADR-002-distribution.md) |
| ADR-003 | live Recorder, history second | [decisions/ADR-003-activity-source.md](decisions/ADR-003-activity-source.md) |
| ADR-004 | one SQLite file | [decisions/ADR-004-data-store.md](decisions/ADR-004-data-store.md) |
| ADR-005 | GitHub Actions, verify | [decisions/ADR-005-ci.md](decisions/ADR-005-ci.md) |
| ADR-006 | Preact, bridge, lockdown | [decisions/ADR-006-web-ui.md](decisions/ADR-006-web-ui.md) |
| ADR-007 | OpenHolidays behind port | [decisions/ADR-007-public-holidays.md](decisions/ADR-007-public-holidays.md) |
| ADR-008 | plan inputs stored | [decisions/ADR-008-plan-data.md](decisions/ADR-008-plan-data.md) |
| ADR-009 | gestures to the domain | [002 concept §2](features/002-holiday-planner/concept.md) |
| ADR-010 | week answer carries picture | [003 concept §2](features/003-today-and-week/concept.md) |
| ADR-011 | one window, `window.json` | [003 concept §2](features/003-today-and-week/concept.md) |

Requirements in force: FR-001…FR-015, NFR-001…NFR-007 — FR-001…006, NFR-002…004 in 001; FR-007…010, NFR-001 as
amended, NFR-006, NFR-007 in 002; FR-011…015 in 003; NFR-005 in all three.
