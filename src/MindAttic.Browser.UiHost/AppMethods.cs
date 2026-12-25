using MindAttic.Browser.Contract;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Launch;

namespace MindAttic.Browser.UiHost;

/// <summary>
/// The contract's methods (contract.ts in the Electron app; docs/electron/CONTRACT.md), each what a control of the WPF
/// window did. A web page can't call them: the page view has no preload, and the socket wants the launch token.
/// </summary>
public sealed class AppMethods(BrowserModel model, BrowserSettingsStore store, ScreenshotFiles screenshots, TimeProvider time, ILogger<AppMethods> logger)
    : IMindAtticBrowserMethods
{
    /// <summary>The cog's actions (MainWindow.BuildCogActions): what can have its own toolbar button.</summary>
    private static readonly string[] Actions = ["screenshot", "record", "openFolder", "history", "autowebnav", "settings"];

    public Task<UrlResult> BrowserUrlNormalizeAsync(UrlNormalizeParams parameters, CancellationToken cancellationToken)
    {
        InputLimits.RequireLength(parameters.Text, InputLimits.AddressLength, "text");
        var url = BrowserTarget.NormalizeUrl(parameters.Text, model.Read(s => s.SearchUrl));
        return Task.FromResult(new UrlResult(InputLimits.PageAddress(url, "text")));
    }

    public Task<SavedResult> BrowserVisitRecordAsync(Page parameters, CancellationToken cancellationToken)
    {
        var url = InputLimits.PageAddress(parameters.Url);
        var (title, now) = (InputLimits.Title(parameters.Title), time.GetLocalNow());
        return Task.FromResult(new SavedResult(model.Change(s => { s.RecordVisit(url, title, now); return true; }).Saved));
    }

    public Task<UpdatedResult> BrowserTitleUpdateAsync(TitleUpdateParams parameters, CancellationToken cancellationToken)
    {
        var url = InputLimits.PageAddress(parameters.Url);
        return Task.FromResult(new UpdatedResult(InputLimits.Title(parameters.Title) is { } title && model.UpdateTitle(url, title)));
    }

    public Task<SavedResult> BrowserFavoritesStarAsync(Page parameters, CancellationToken cancellationToken)
    {
        var address = BrowserSettings.RedactSecrets(InputLimits.PageAddress(parameters.Url));
        var name = InputLimits.Title(parameters.Title) is { } title ? BrowserSettings.RedactSecrets(title) : null;
        var now = time.GetLocalNow();
        var saved = model.Change(s => { s.Star(address, name, now); return true; }).Saved;
        logger.LogInformation("Starred {Url}", address);
        return Task.FromResult(new SavedResult(saved));
    }

    public Task<SavedResult> BrowserFavoritesUnstarAsync(PageRef parameters, CancellationToken cancellationToken)
    {
        var url = InputLimits.PageAddress(parameters.Url);
        var address = BrowserSettings.RedactSecrets(url);
        var now = time.GetLocalNow();
        // As it is too: the WPF Browser stores a favorite's address unredacted.
        var saved = model.Change(s => { s.Unstar(url, now); s.Unstar(address, now); return true; }).Saved;
        logger.LogInformation("Unstarred {Url}", address);
        return Task.FromResult(new SavedResult(saved));
    }

    public Task<StarredResult> BrowserFavoritesIsStarredAsync(PageRef parameters, CancellationToken cancellationToken) =>
        throw NotBuilt(MindAtticBrowserMethodNames.BrowserFavoritesIsStarred, "M.BRWS-T117");

    public Task<HistoryPage> BrowserHistoryReadAsync(HistoryReadParams parameters, CancellationToken cancellationToken) =>
        throw NotBuilt(MindAtticBrowserMethodNames.BrowserHistoryRead, "M.BRWS-T121");

    public Task<FlushResult> BrowserHistoryFlushNextAsync(NoParams parameters, CancellationToken cancellationToken)
    {
        var now = time.GetLocalNow();
        var ((count, label), saved) = model.Change(s => s.FlushNextHistoryBucket(now));
        if (count > 0) logger.LogInformation("Cleared {Count} history entries from {Label}", count, label);
        return Task.FromResult(new FlushResult(count, label, saved));
    }

    public Task<PinnedResult> BrowserPinnedToggleAsync(PinnedToggleParams parameters, CancellationToken cancellationToken)
    {
        var id = parameters.Id;
        if (!Actions.Contains(id, StringComparer.Ordinal)) throw InputLimits.Invalid("id", "id is not one of the cog's actions.");
        var pin = !model.Read(s => s.PinnedActions.Contains(id));
        return Task.FromResult(new PinnedResult(pin, model.Change(s => { s.SetPinned(id, pin); return true; }).Saved));
    }

    public Task<OpenSettingsResult> BrowserSettingsOpenAsync(NoParams parameters, CancellationToken cancellationToken) =>
        Task.FromResult(new OpenSettingsResult(VaultSettings.Open(BrowserSettingsStore.AppBucket), store.FilePath));

    public Task<ScreenshotResult> BrowserCaptureSaveScreenshotAsync(SaveScreenshotParams parameters, CancellationToken cancellationToken)
    {
        if (parameters.Url is { } url) InputLimits.PageAddress(url);
        var folder = model.Read(s => s.ResolvedCaptureFolder());
        return Task.FromResult(new ScreenshotResult(screenshots.Save(folder, parameters.Url, parameters.Png, parameters.Crop)));
    }

    public Task<OpenFolderResult> BrowserCaptureOpenFolderAsync(OpenFolderParams parameters, CancellationToken cancellationToken)
    {
        if (parameters.Url is { } url) InputLimits.PageAddress(url);
        var (folder, opened) = screenshots.OpenFolder(model.Read(s => s.ResolvedCaptureFolder()), parameters.Url);
        return Task.FromResult(new OpenFolderResult(folder, opened));
    }

    public Task<Done> BrowserOperatorSendAsync(OperatorSendParams parameters, CancellationToken cancellationToken) =>
        throw NotBuilt(MindAtticBrowserMethodNames.BrowserOperatorSend, "M.BRWS-T104");

    public Task<Done> BrowserOperatorStopAsync(NoParams parameters, CancellationToken cancellationToken) =>
        throw NotBuilt(MindAtticBrowserMethodNames.BrowserOperatorStop, "M.BRWS-T104");

    /// <summary>What a method the contract declares ahead of its ticket answers: the code of one the host doesn't have.</summary>
    private static HostMethodException NotBuilt(string method, string ticket) =>
        new(JsonRpcErrorCodes.MethodNotFound, $"{method} is not built yet ({ticket}).", new { method });
}
