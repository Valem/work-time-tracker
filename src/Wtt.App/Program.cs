using Wtt.App.Bridge;
using Wtt.App.Data;
using Wtt.App.Recording;
using Wtt.App.Windowing;
using Wtt.Domain.Time;
using Wtt.Infrastructure.Diagnostics;
using WindowsApplication = System.Windows.Forms.Application;

namespace Wtt.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var options = AppOptions.Parse(args);
        var folders = AppFolders.For(options);
        var log = new ErrorLog(folders.ErrorLogFile, "wtt");

        // Before the Recorder is started or the data file opened: a later start only brings the open window forward.
        using var instance = AppInstance.Take(folders.Data, log);
        if (!instance.IsFirst && instance.HandOver())
        {
            return;
        }

        AppLocale.ApplyToHost();
        ApplicationConfiguration.Initialize();
        WindowsApplication.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        WindowsApplication.ThreadException += (_, e) => log.Write("Unhandled error in the window", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Write("Unhandled error", e.ExceptionObject as Exception);

        var recorder = RecorderLauncher.ForThisSession(folders.ProgramFolder, options.DataFolder, log);
        recorder.EnsureRunning();

        var clock = TimeProvider.System;
        using var stopping = new CancellationTokenSource();
        bool RecorderRunning() => RecorderLauncher.IsRunning(folders.Data);
        var data = Task.Run(() => AppServices.OpenAsync(folders.Data, RecorderRunning, log, clock, stopping.Token));
        _ = NeedThisYearAsync(data, clock, log);
        var saveDialog = new WindowSaveDialog();
        var bridge = new BridgeHost(new BridgeHandlers(data, RecorderRunning, clock, saveDialog), log);

        var placements = new WindowPlacementFile(folders.Data.WindowPlacementFile, log);
        var window = new MainForm(folders, log, bridge, data, PlacementAtStart(instance, placements), WindowLook.ForThisSession());
        saveDialog.BelongTo(window);
        instance.ComeForward += () =>
        {
            window.ComeForward();
            recorder.EnsureRunning();
        };
        window.FormClosed += (_, _) =>
        {
            instance.StopAnswering();
            if (instance.IsFirst)
            {
                placements.Save(window.Placement);
            }

            instance.Release();
        };

        WindowsApplication.Run(window);
        stopping.Cancel();
    }

    /// <summary>
    /// Only the window holding the lock keeps a placement; one opened beside it after a failed hand-over opens at its
    /// first size, as on a fresh data folder.
    /// </summary>
    private static WindowPlacement? PlacementAtStart(IAppInstance instance, IWindowPlacements placements)
    {
        if (!instance.IsFirst)
        {
            return null;
        }

        var screens = Screen.AllScreens.Select(screen => screen.WorkingArea).ToList();
        var primary = Screen.PrimaryScreen?.WorkingArea ?? Rectangle.Empty;
        return placements.Read()?.OnScreens(screens, primary);
    }

    /// <summary>App start needs this year's public holidays; a data file that failed to open is the window's to show.</summary>
    private static async Task NeedThisYearAsync(Task<AppServices> data, TimeProvider clock, ErrorLog log)
    {
        await ((Task)data).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!data.IsCompletedSuccessfully)
        {
            return;
        }

        try
        {
            var today = clock.GetLocalNow().LocalDate();
            await data.Result.Needs.NeedAsync(today, today);
        }
        catch (Exception failure)
        {
            log.Write("Asking for this year's public holidays at start", failure);
        }
    }
}
