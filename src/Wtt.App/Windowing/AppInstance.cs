using System.Diagnostics;
using System.Runtime.InteropServices;
using Wtt.Infrastructure;
using Wtt.Infrastructure.Diagnostics;

namespace Wtt.App.Windowing;

/// <summary>One App window per user session and data folder.</summary>
internal interface IAppInstance : IDisposable
{
    /// <summary>Whether this process holds the lock: it shows the window and keeps its placement.</summary>
    bool IsFirst { get; }

    /// <summary>
    /// Lets the holder take the foreground and signals it to come forward: true once it acknowledged within 1 s. Not
    /// acknowledged, this process tries for the lock and signals again by turns — whichever start took the lock answers —
    /// and starts as the first once it holds the lock.
    /// </summary>
    bool HandOver();

    /// <summary>
    /// A later start asked the holder's window to come forward; raised off the window's thread. A handler must not wait
    /// for the window's thread: closing waits for the signals' thread to end.
    /// </summary>
    event Action? ComeForward;

    /// <summary>
    /// At close, before the placement is written: no more signals answered, so a later start waits for the lock and reads
    /// the placement written after this.
    /// </summary>
    void StopAnswering();

    /// <summary>At close, after the placement is written: no more signals answered, the lock released.</summary>
    void Release();
}

/// <summary>
/// The lock and its signals are named kernel objects in this session's namespace, scoped to the data folder like the
/// Recorder's mutex, so an App on another folder — a trial run — never answers or signals the person's own.
/// </summary>
internal sealed class AppInstance : IAppInstance
{
    /// <summary>ASFW_ANY: the holder is whichever process answers the signal.</summary>
    private const int AnyProcess = -1;

    private static readonly TimeSpan AcknowledgedWithin = TimeSpan.FromSeconds(1);

    /// <summary>A holder that stopped answering is closing: it writes its placement and releases the lock.</summary>
    private static readonly TimeSpan ClosingHolderLeavesWithin = TimeSpan.FromSeconds(10);

    /// <summary>Between attempts a start signals again, so another start that took the lock meanwhile can answer.</summary>
    private static readonly TimeSpan LockAttemptWithin = TimeSpan.FromMilliseconds(500);

    /// <summary>Two later starts at once take turns, so each is acknowledged on its own.</summary>
    private static readonly TimeSpan TurnWithin = TimeSpan.FromSeconds(5);

    private readonly Mutex instance;
    private readonly EventWaitHandle comeForward;
    private readonly EventWaitHandle acknowledged;
    private readonly string turnName;
    private readonly ManualResetEvent stopAnswering = new(initialState: false);
    private readonly ErrorLog log;
    private Thread? listener;

    private AppInstance(DataFolder data, ErrorLog log)
    {
        this.log = log;
        var name = data.AppInstanceName;
        turnName = $"{name}.HandOver";
        instance = new Mutex(initiallyOwned: true, name, out var createdNew);
        try
        {
            comeForward = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, $"{name}.ComeForward");
            acknowledged = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, $"{name}.Acknowledged");
        }
        catch
        {
            comeForward?.Dispose();
            if (createdNew)
            {
                instance.ReleaseMutex();
            }

            instance.Dispose();
            throw;
        }

        if (createdNew)
        {
            BecomeFirst();
        }
    }

    public event Action? ComeForward;

    public bool IsFirst { get; private set; }

    /// <summary>
    /// The lock for this session and data folder, held or not. Where its objects cannot be opened — another program, or
    /// this one elevated, made them with other rights — the App runs on its own, as before this lock existed.
    /// </summary>
    public static IAppInstance Take(DataFolder data, ErrorLog log)
    {
        try
        {
            return new AppInstance(data, log);
        }
        catch (Exception failure) when (CannotOpen(failure))
        {
            log.Write("The window's instance lock could not be taken; this window opens on its own", failure);
            return new LoneInstance();
        }
    }

    public bool HandOver()
    {
        if (IsFirst)
        {
            return false;
        }

        AllowSetForegroundWindow(AnyProcess);
        using var turn = OpenTurn();
        if (SignalHolder(turn))
        {
            return true;
        }

        log.Write($"The open window on this data folder did not answer within {AcknowledgedWithin.TotalSeconds:0} s; waiting for it to close");
        var waited = Stopwatch.StartNew();
        while (waited.Elapsed < ClosingHolderLeavesWithin)
        {
            if (TakeLock(LockAttemptWithin))
            {
                BecomeFirst();
                return false;
            }

            if (SignalHolder(turn))
            {
                return true;
            }
        }

        log.Write($"The open window on this data folder kept its lock for {ClosingHolderLeavesWithin.TotalSeconds:0} s; opening a window of its own");
        return false;
    }

    public void StopAnswering()
    {
        stopAnswering.Set();
        listener?.Join();
        listener = null;
    }

    public void Release()
    {
        StopAnswering();
        if (IsFirst)
        {
            instance.ReleaseMutex();
            IsFirst = false;
        }
    }

    public void Dispose()
    {
        Release();
        instance.Dispose();
        comeForward.Dispose();
        acknowledged.Dispose();
        stopAnswering.Dispose();
    }

    /// <summary>Without its turn object a start signals as it comes, as the only one would.</summary>
    private Mutex? OpenTurn()
    {
        try
        {
            return new Mutex(initiallyOwned: false, turnName);
        }
        catch (Exception failure) when (CannotOpen(failure))
        {
            log.Write("The hand-over's turn could not be taken; signalling the open window without it", failure);
            return null;
        }
    }

    private bool SignalHolder(Mutex? turn)
    {
        var myTurn = turn is not null && TakeTurn(turn);
        try
        {
            acknowledged.Reset();
            comeForward.Set();
            if (acknowledged.WaitOne(AcknowledgedWithin))
            {
                return true;
            }

            comeForward.Reset();
            return acknowledged.WaitOne(TimeSpan.Zero);
        }
        finally
        {
            if (myTurn)
            {
                turn?.ReleaseMutex();
            }
        }
    }

    /// <summary>A named object made by another program or with other rights, or by that name of another kind.</summary>
    private static bool CannotOpen(Exception failure) =>
        failure is UnauthorizedAccessException or WaitHandleCannotBeOpenedException or IOException;

    private static bool TakeTurn(Mutex turn)
    {
        try
        {
            return turn.WaitOne(TurnWithin);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    /// <summary>A holder that ended without releasing the lock leaves it abandoned, and this process then holds it.</summary>
    private bool TakeLock(TimeSpan within)
    {
        try
        {
            return instance.WaitOne(within);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private void BecomeFirst()
    {
        IsFirst = true;
        comeForward.Reset();
        listener = new Thread(Answer) { IsBackground = true, Name = "Come-forward signals" };
        listener.Start();
    }

    private void Answer()
    {
        WaitHandle[] signals = [stopAnswering, comeForward];
        while (WaitHandle.WaitAny(signals) == 1)
        {
            acknowledged.Set();
            try
            {
                ComeForward?.Invoke();
            }
            catch (Exception failure)
            {
                log.Write("Bringing the window forward for a later start failed", failure);
            }
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int processId);
}

/// <summary>A window without the lock: it keeps its placement and is never signalled.</summary>
internal sealed class LoneInstance : IAppInstance
{
    public event Action? ComeForward
    {
        add { }
        remove { }
    }

    public bool IsFirst => true;

    public bool HandOver() => false;

    public void StopAnswering()
    {
    }

    public void Release()
    {
    }

    public void Dispose()
    {
    }
}
