using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Wtt.App.Bridge;
using Wtt.App.Web;
using Wtt.App.Windowing;
using Wtt.Infrastructure.Diagnostics;

namespace Wtt.App;

/// <summary>
/// The app's one window: a web view on the app's own pages, answering their bridge messages off the window's thread.
/// When the pages cannot be shown — no runtime, a crashed page, a data file it cannot use — the window shows the host's
/// own message instead and stays that way until the app is restarted. It opens where it was left, or at its first size in
/// the middle of the primary screen, and keeps its normal bounds for the next start.
/// </summary>
internal sealed class MainForm : Form
{
    private const int WmSettingChange = 0x001A;
    private const int WmTimeChange = 0x001E;

    private static readonly Size FirstClientSize = new(1100, 720);

    private readonly AppFolders folders;
    private readonly ErrorLog log;
    private readonly BridgeHost bridge;
    private readonly Task data;
    private WebView2? view;
    private Rectangle normalBounds;
    private FormWindowState shownState;

    public MainForm(AppFolders folders, ErrorLog log, BridgeHost bridge, Task data, WindowPlacement? placement, WindowLook look)
    {
        this.folders = folders;
        this.log = log;
        this.bridge = bridge;
        this.data = data;
        Text = "Work Time Tracker";
        Icon = LoadIcon();
        BackColor = look.Background;
        ForeColor = look.Text;
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.Manual;
        PlaceAt(placement);
        view = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = look.Background };
        Controls.Add(view);
    }

    /// <summary>Where and how large the window is in its normal state, and whether it is maximized, or was before it was minimized.</summary>
    public WindowPlacement Placement => new(normalBounds, shownState == FormWindowState.Maximized);

    /// <summary>A later start's signal, from any thread: the window restored as it was before it was minimized, and activated.</summary>
    public void ComeForward()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(() =>
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    WindowState = shownState;
                }

                Activate();
            });
        }
        catch (InvalidOperationException)
        {
            // The window is closing.
        }
    }

    private void PlaceAt(WindowPlacement? placement)
    {
        if (placement is null)
        {
            ClientSize = FirstClientSize;
            var primary = Screen.PrimaryScreen?.WorkingArea ?? Rectangle.Empty;
            Location = WindowPlacement.Centred(Size, primary);
            shownState = FormWindowState.Normal;
        }
        else
        {
            Bounds = placement.Normal;
            shownState = placement.Maximized ? FormWindowState.Maximized : FormWindowState.Normal;
            WindowState = shownState;
        }

        normalBounds = Bounds;
    }

    private static Icon LoadIcon()
    {
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("wtt.ico")
            ?? throw new InvalidOperationException("The embedded window icon is missing.");
        return new Icon(stream);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _ = ShowProblemIfDataFailsAsync();
        try
        {
            await ShowAppContentAsync();
        }
        catch (WebView2RuntimeNotFoundException failure)
        {
            log.Write("The WebView2 runtime is not installed", failure);
            ShowProblem(HostMessages.WebViewMissing);
        }
        catch (Exception failure)
        {
            log.Write("The window could not show its pages", failure);
            ShowProblem(HostMessages.PagesFailed(log.Path));
        }
    }

    /// <summary>A minimized window hides the page, so it notices when it is shown again and refreshes.</summary>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var state = WindowState;
        if (view is not null)
        {
            view.Visible = state != FormWindowState.Minimized;
        }

        if (state != FormWindowState.Minimized)
        {
            shownState = state;
        }

        KeepNormalBounds();
    }

    protected override void OnMove(EventArgs e)
    {
        base.OnMove(e);
        KeepNormalBounds();
    }

    private void KeepNormalBounds()
    {
        if (WindowState == FormWindowState.Normal)
        {
            normalBounds = Bounds;
        }
    }

    /// <summary>
    /// Windows announces a clock or time-zone change to every top-level window; .NET keeps the zone it read first, so
    /// the cache is dropped and "today", the status time and a saved rule's date follow the new zone.
    /// </summary>
    protected override void WndProc(ref Message m)
    {
        if (m.Msg is WmTimeChange or WmSettingChange)
        {
            TimeZoneInfo.ClearCachedData();
        }

        base.WndProc(ref m);
    }

    private async Task ShowAppContentAsync()
    {
        var policy = WebViewPolicy.ForThisBuild;
        WebViewLockdown.ClearEnvironmentOverrides(policy);
        NetworkPrediction.TurnOff(folders.WebViewDataFolder);
        var environment = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: folders.WebViewDataFolder,
            options: WebViewLockdown.EnvironmentOptions(AppLocale.Name));
        WebViewLockdown.EnsureProfileIn(environment, folders.WebViewDataFolder, policy);
        if (view is null)
        {
            return;
        }

        await view.EnsureCoreWebView2Async(environment);
        view.AllowExternalDrop = false;

        var core = view.CoreWebView2;
        NetworkPrediction.EnsureTurnedOffFor(core.Profile, folders.WebViewDataFolder, policy);
        WebViewLockdown.Apply(core, policy, log);
        core.ProcessFailed += OnProcessFailed;
        core.WebMessageReceived += OnWebMessageReceived;
        core.SetVirtualHostNameToFolderMapping(LocalContent.HostName, folders.ContentFolder, CoreWebView2HostResourceAccessKind.Deny);
        core.Navigate(LocalContent.StartPage(AppLocale.Name).AbsoluteUri);
    }

    private async Task ShowProblemIfDataFailsAsync()
    {
        try
        {
            await data;
        }
        catch (Exception failure)
        {
            log.Write("The data file could not be opened", failure);
            ShowProblem(HostMessages.DataFileUnavailable(log.Path));
        }
    }

    /// <summary>The message is read here, on the window's thread; reading the data and answering runs on the thread pool.</summary>
    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var source = e.Source;
            var json = e.WebMessageAsJson;
            var reply = await Task.Run(() => bridge.AnswerAsync(source, json));
            if (reply is null)
            {
                return;
            }

            view?.CoreWebView2?.PostWebMessageAsJson(reply.Json);
            if (reply.DataFileFailed)
            {
                ShowProblem(HostMessages.DataFileUnavailable(log.Path));
            }
        }
        catch (Exception failure)
        {
            log.Write("Answering the page failed", failure);
        }
    }

    /// <summary>A crashed page is not reloaded: the window asks to restart the app.</summary>
    private void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.RenderProcessExited or CoreWebView2ProcessFailedKind.BrowserProcessExited)
        {
            BeginInvoke(() => ShowProblem(HostMessages.PageCrashed));
        }
    }

    /// <summary>The first problem stays: the web view is gone, and a later one would only replace its explanation.</summary>
    private void ShowProblem(string message)
    {
        if (view is null)
        {
            return;
        }

        Controls.Remove(view);
        view.Dispose();
        view = null;
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Padding = new Padding(32),
            Font = new Font(Font.FontFamily, 11f),
            Text = message,
        });
    }
}
