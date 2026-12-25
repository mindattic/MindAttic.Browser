using System.Globalization;
using MindAttic.Browser.Contract;
using MindAttic.Components.Electron.Host;

namespace MindAttic.Browser.UiHost;

/// <summary>
/// The browser's settings, favorites, history and pinned actions, and the state paths that show them. Everything that
/// reads or changes them goes through one gate: calls run at the same time, and <see cref="BrowserSettings"/> and
/// <see cref="BrowserSettingsStore"/> are not thread-safe.
/// </summary>
public sealed class BrowserModel
{
    /// <summary>The history window sent to the app moves on by <see cref="HistoryStep"/> visits at a time, so that a
    /// visit is one added entry and not every entry moved up by one.</summary>
    private const int HistoryShown = 500;
    private const int HistoryStep = 250;

    /// <summary>How long a title waits for another change to be saved with.</summary>
    private static readonly TimeSpan TitleSaveDelay = TimeSpan.FromSeconds(2);

    private readonly Lock gate = new();
    private readonly BrowserSettingsStore store;
    private readonly IElectronState state;
    private readonly ILogger<BrowserModel> logger;
    private readonly BrowserSettings settings;
    private readonly ITimer titleTimer;
    private bool titleSaveDue;

    public BrowserModel(BrowserSettingsStore store, IElectronState state, TimeProvider time, ILogger<BrowserModel> logger)
    {
        (this.store, this.state, this.logger) = (store, state, logger);
        settings = store.Load();
        titleTimer = time.CreateTimer(_ => SaveTitles(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        lock (gate) Publish();
    }

    /// <summary>Reads something from the settings as they are now.</summary>
    public T Read<T>(Func<BrowserSettings, T> read)
    {
        lock (gate) return read(settings);
    }

    /// <summary>
    /// Makes a change on the settings file and in the state (see <see cref="BrowserSettingsStore.Change{T}"/>). When the
    /// file can't be written the change still shows, <c>Saved</c> is false, and the next change saves it too.
    /// </summary>
    public (T Value, bool Saved) Change<T>(Func<BrowserSettings, T> change)
    {
        lock (gate)
        {
            var result = store.Change(settings, change);
            if (result.Error is { } error) logger.LogWarning(error, "Could not save settings");
            Publish();
            return (result.Value, result.Error is null);
        }
    }

    /// <summary>Gives the newest visit to the address its title; false when there is none, or it has that title.</summary>
    public bool UpdateTitle(string url, string title)
    {
        lock (gate)
        {
            if (!store.UpdateTitle(settings, url, title)) return false;
            Publish();
            // Not put off by the next title: a page can change its own every second.
            if (!titleSaveDue) titleTimer.Change(TitleSaveDelay, Timeout.InfiniteTimeSpan);
            titleSaveDue = true;
            return true;
        }
    }

    /// <summary>
    /// Takes in what another process wrote to the file. This process's own saves come here too, as the watcher can't
    /// tell them apart, and end here: the file then says what the state already does, so nothing is sent.
    /// </summary>
    public void Refresh()
    {
        lock (gate)
        {
            if (store.RefreshSettingsInto(settings)) logger.LogInformation("Settings updated from the settings file");
            Publish();
        }
    }

    /// <summary>Saves the titles, and any change that couldn't be saved before.</summary>
    public void SaveTitles()
    {
        lock (gate)
        {
            titleSaveDue = false;
            if (store.HasUnsaved) Change(_ => true);
        }
    }

    /// <summary>The caller holds the gate. A path whose value is what it was sends nothing.</summary>
    private void Publish()
    {
        state.Set(MindAtticBrowserStatePaths.BrowserSettings, new SettingsState(
            settings.HomePage, settings.SearchUrl, settings.CaptureFolder, settings.CopyToClipboard, settings.CropScreenshots));
        state.Set(MindAtticBrowserStatePaths.BrowserPinned, new PinnedState([.. settings.PinnedActions]));
        state.Set(MindAtticBrowserStatePaths.BrowserFavorites, new FavoritesState(
            [.. settings.ActiveFavorites().Select(f => new FavoriteItem(f.Url, f.Title, Iso(f.AddedAt)))]));

        var total = settings.History.Count;
        var skipped = total <= HistoryShown ? 0 : (total - HistoryShown + HistoryStep - 1) / HistoryStep * HistoryStep;
        state.Set(MindAtticBrowserStatePaths.BrowserHistory, new HistoryState(
            [.. settings.History.OrderBy(h => h.VisitedAt).Skip(skipped).Select(h => new HistoryItem(h.Url, h.Title, Iso(h.VisitedAt)))], total));
    }

    /// <summary>A time as System.Text.Json writes one, which the settings file has too.</summary>
    private static string Iso(DateTimeOffset time) => time.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz", CultureInfo.InvariantCulture);
}
