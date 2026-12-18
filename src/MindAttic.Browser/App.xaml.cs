using System.Windows;
using MindAttic.Media.Capture.Wpf;

namespace MindAttic.Browser;

/// <summary>
/// MindAttic Browser: a WebView2 browser for everyday browsing that can screenshot (with a crop lightbox) or record
/// any page straight to the clipboard, and can serve a local site folder as if it were deployed.
/// <code>
/// MindAttic.Browser.exe https://mindattic.com -capture video
/// MindAttic.Browser.exe D:\Projects\MindAttic\MindAttic.Web\mindattic.com -capture screen 5
/// MindAttic.Browser.exe https://mindattic.com --profile %LOCALAPPDATA%\MindAttic\TourGroup\browser
/// </code>
/// </summary>
public partial class App : Application
{
    internal static BrowserSettingsStore SettingsStore { get; } = new();
    internal static BrowserSettings Settings { get; private set; } = new();
    internal static WpfCapture CaptureHandle { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Contains(MindAttic.Vault.Settings.Manifest.SettingsManifestCommand.Switch, StringComparer.OrdinalIgnoreCase))
        {
            SettingsStore.Load();
            Shutdown();
            return;
        }
        BrowserLog.Start();
        var log = BrowserLog.For("App");
        DispatcherUnhandledException += (_, x) => { log.Fatal(x.Exception, "Unhandled on the UI thread"); x.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, x) => log.Fatal(x.ExceptionObject as Exception, "Unhandled");
        TaskScheduler.UnobservedTaskException += (_, x) => log.Error(x.Exception, "Unobserved task exception");

        Settings = SettingsStore.Load();
        var target = BrowserTarget.Parse(e.Args, home: Settings.HomePage, searchUrl: Settings.SearchUrl);
        var folder = Settings.ResolvedCaptureFolder();
        CaptureHandle = CaptureWpf.Init(this, e.Args, o =>
        {
            o.AppName = target.AppName;
            o.OutputRoot = folder;
        });
        log.Information("Started {Version} on {Target}", typeof(App).Assembly.GetName().Version, target.Url);
        MainWindow = new MainWindow(target);
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        BrowserLog.Stop();
        base.OnExit(e);
    }
}
