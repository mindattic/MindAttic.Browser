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
        state.Set(StatePaths.Settings, new SettingsState(
            settings.HomePage, settings.SearchUrl, settings.CaptureFolder, settings.CopyToClipboard, settings.CropScreenshots));
        state.Set(StatePaths.Pinned, new PinnedState([.. settings.PinnedActions]));
        state.Set(StatePaths.Favorites, new FavoritesState(
            [.. settings.ActiveFavorites().Select(f => new FavoriteItem(f.Url, f.Title, f.AddedAt))]));

        var total = settings.History.Count;
        var skipped = total <= HistoryShown ? 0 : (total - HistoryShown + HistoryStep - 1) / HistoryStep * HistoryStep;
        state.Set(StatePaths.History, new HistoryState(
            [.. settings.History.OrderBy(h => h.VisitedAt).Skip(skipped).Select(h => new HistoryItem(h.Url, h.Title, h.VisitedAt))], total));
    }
}

/// <summary>The state paths; their shapes are the records below.</summary>
public static class StatePaths
{
    public const string Settings = "browser.settings";
    public const string Pinned = "browser.pinned";
    public const string Favorites = "browser.favorites";
    public const string History = "browser.history";
}

public sealed record SettingsState(string HomePage, string SearchUrl, string CaptureFolder, bool CopyToClipboard, bool CropScreenshots);

public sealed record PinnedState(IReadOnlyList<string> Actions);

/// <summary>Starred pages, newest first.</summary>
public sealed record FavoritesState(IReadOnlyList<FavoriteItem> Items);

public sealed record FavoriteItem(string Url, string Title, DateTimeOffset AddedAt);

/// <summary>The newest visits, newest last, and how many there are in all.</summary>
public sealed record HistoryState(IReadOnlyList<HistoryItem> Entries, int Total);

public sealed record HistoryItem(string Url, string Title, DateTimeOffset VisitedAt);
