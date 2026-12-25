using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Launch;

namespace MindAttic.Browser.UiHost;

/// <summary>
/// The methods the Electron app calls (docs/electron/CONTRACT.md), each what a control of the WPF window did. A web page
/// can't call them: the page view has no preload, and the socket wants the launch token.
/// </summary>
public sealed class AppMethods(BrowserModel model, BrowserSettingsStore store, ScreenshotFiles screenshots, TimeProvider time, ILogger<AppMethods> logger)
{
    /// <summary>The cog's actions (MainWindow.BuildCogActions): what can have its own toolbar button.</summary>
    private static readonly string[] Actions = ["screenshot", "record", "openFolder", "history", "autowebnav", "settings"];

    /// <summary>What the address bar's text opens: an address, or a search for it.</summary>
    [HostMethod("browser.url.normalize")]
    public UrlResult NormalizeUrl(string text)
    {
        InputLimits.RequireLength(text, InputLimits.AddressLength, "text");
        return new UrlResult(InputLimits.PageAddress(BrowserTarget.NormalizeUrl(text, model.Read(s => s.SearchUrl)), "text"));
    }

    /// <summary>A page has loaded.</summary>
    [HostMethod("browser.visit.record")]
    public SavedResult RecordVisit(string url, string? title = null)
    {
        InputLimits.PageAddress(url);
        var (safeTitle, now) = (InputLimits.Title(title), time.GetLocalNow());
        return new SavedResult(model.Change(s => { s.RecordVisit(url, safeTitle, now); return true; }).Saved);
    }

    /// <summary>The page's title came, or changed, after its visit was recorded. A blank one is ignored.</summary>
    [HostMethod("browser.title.update")]
    public UpdatedResult UpdateTitle(string url, string title)
    {
        InputLimits.PageAddress(url);
        return new UpdatedResult(InputLimits.Title(title) is { } text && model.UpdateTitle(url, text));
    }

    [HostMethod("browser.favorites.star")]
    public SavedResult Star(string url, string? title = null)
    {
        var address = BrowserSettings.RedactSecrets(InputLimits.PageAddress(url));
        var name = InputLimits.Title(title) is { } text ? BrowserSettings.RedactSecrets(text) : null;
        var now = time.GetLocalNow();
        var saved = model.Change(s => { s.Star(address, name, now); return true; }).Saved;
        logger.LogInformation("Starred {Url}", address);
        return new SavedResult(saved);
    }

    [HostMethod("browser.favorites.unstar")]
    public SavedResult Unstar(string url)
    {
        var address = BrowserSettings.RedactSecrets(InputLimits.PageAddress(url));
        var now = time.GetLocalNow();
        // As it is too: the WPF Browser stores a favorite's address unredacted.
        var saved = model.Change(s => { s.Unstar(url, now); s.Unstar(address, now); return true; }).Saved;
        logger.LogInformation("Unstarred {Url}", address);
        return new SavedResult(saved);
    }

    /// <summary>Clears the narrowest of 15 minutes, an hour, a day, a week and everything that has a visit in it.</summary>
    [HostMethod("browser.history.flushNext")]
    public FlushResult FlushNext()
    {
        var now = time.GetLocalNow();
        var ((count, label), saved) = model.Change(s => s.FlushNextHistoryBucket(now));
        if (count > 0) logger.LogInformation("Cleared {Count} history entries from {Label}", count, label);
        return new FlushResult(count, label, saved);
    }

    /// <summary>Gives a cog action its own toolbar button, or takes it away.</summary>
    [HostMethod("browser.pinned.toggle")]
    public PinnedResult TogglePinned(string id)
    {
        if (!Actions.Contains(id, StringComparer.Ordinal)) throw InputLimits.Invalid("id", "id is not one of the cog's actions.");
        var pin = !model.Read(s => s.PinnedActions.Contains(id));
        return new PinnedResult(pin, model.Change(s => { s.SetPinned(id, pin); return true; }).Saved);
    }

    /// <summary>Opens the browser's tab in MindAttic Vault; its edits come back as state.</summary>
    [HostMethod("browser.settings.open")]
    public OpenSettingsResult OpenSettings() => new(VaultSettings.Open(BrowserSettingsStore.AppBucket), store.FilePath);

    /// <summary>Crops the picture and saves it in the capture folder, under the page's site and the time.</summary>
    [HostMethod("browser.capture.saveScreenshot")]
    public ScreenshotResult SaveScreenshot(string png, CropBox? crop = null, string? url = null)
    {
        if (url is not null) InputLimits.PageAddress(url);
        return new ScreenshotResult(screenshots.Save(model.Read(s => s.ResolvedCaptureFolder()), url, png, crop));
    }

    /// <summary>Opens the page's capture folder in Explorer, or the whole one when the site has no captures yet.</summary>
    [HostMethod("browser.capture.openFolder")]
    public OpenFolderResult OpenFolder(string? url = null)
    {
        if (url is not null) InputLimits.PageAddress(url);
        var (folder, opened) = screenshots.OpenFolder(model.Read(s => s.ResolvedCaptureFolder()), url);
        return new OpenFolderResult(folder, opened);
    }
}

/// <summary>A part of the picture, in its pixels.</summary>
public sealed record CropBox(int X, int Y, int Width, int Height);

public sealed record UrlResult(string Url);

/// <summary>False when the settings file couldn't be written: the change shows, and is saved with the next one.</summary>
public sealed record SavedResult(bool Saved);

/// <summary>False when no visit to the address is kept, or it has that title.</summary>
public sealed record UpdatedResult(bool Updated);

public sealed record FlushResult(int Count, string Label, bool Saved);

public sealed record PinnedResult(bool Pinned, bool Saved);

/// <summary>Not opened when MindAttic Vault isn't installed; <c>FilePath</c> is then the file to edit.</summary>
public sealed record OpenSettingsResult(bool Opened, string FilePath);

public sealed record ScreenshotResult(string File);

/// <summary>Not opened when the folder isn't there yet.</summary>
public sealed record OpenFolderResult(string Folder, bool Opened);
