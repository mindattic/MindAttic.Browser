using MindAttic.Browser;
using MindAttic.Browser.Contract;
using MindAttic.Browser.UiHost;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Settings.Manifest;

// What the WPF app does with the switch: writes the manifest MindAttic Vault renders, and leaves.
if (args.Contains(SettingsManifestCommand.Switch, StringComparer.OrdinalIgnoreCase))
{
    new BrowserSettingsStore().Load();
    return;
}

// Without args: ASP.NET would read them as settings.
var builder = WebApplication.CreateBuilder();
builder.AddElectronHost(host =>
{
    host.SingleInstance = true;
    // The WPF Browser writes to the same log, as Component "Browser".
    host.LogComponent = "UiHost";
    host.MaxFrameBytes = InputLimits.FrameBytes;
});
builder.AddContract<IMindAtticBrowserMethods, AppMethods>();
builder.Services
    .AddSingleton(new BrowserSettingsStore())
    .AddSingleton<BrowserModel>()
    .AddSingleton<ScreenshotFiles>()
    .AddHostedService<SettingsWatcher>();

var app = builder.Build();
app.MapElectronHost();
app.Run();
