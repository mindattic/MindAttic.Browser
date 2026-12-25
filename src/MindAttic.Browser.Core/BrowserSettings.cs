using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using MindAttic.Vault.Settings;
using MindAttic.Vault.Settings.Manifest;

namespace MindAttic.Browser;

/// <summary>
/// The browser's settings, saved through MindAttic.Vault (%APPDATA%\MindAttic\MindAttic.Browser\settings.json) and
/// edited in MindAttic.Vault.Desktop (the cog's Settings). Favorites and history share the file but are browsing data,
/// not settings, so they stay out of the manifest.
/// </summary>
[SettingsApp(BrowserSettingsStore.AppBucket, "MindAttic.Browser", Icon = "globe",
    Description = "WebView2 browser with page capture and AutoWebNav.")]
public sealed class BrowserSettings
{
    public const string DefaultHomePage = "https://mindattic.com/";
    public const string DefaultSearchUrl = "https://www.bing.com/search?q={query}";
    public const string DefaultCaptureFolder = @"R:\MindAttic\Media\Capture";

    /// <summary>The default before the MindAttic.Media roots (M.BRWS-T42); a saved copy of it loads as <see cref="DefaultCaptureFolder"/>.</summary>
    public const string OldDefaultCaptureFolder = @"R:\MindAttic\Capture";

    /// <summary>Opened at start (without a URL argument) and by the Home button.</summary>
    [Setting("Home page", Group = "Browsing", Order = 1, Help = "Opened at start (without a URL) and by the Home button.")]
    [UrlSetting]
    public string HomePage { get; set; } = DefaultHomePage;

    /// <summary>Address-bar text that isn't a URL is searched here; {query} is replaced by the text.</summary>
    [Setting("Search URL", Group = "Browsing", Order = 2,
        Help = "Address-bar text that isn't a URL is searched here; {query} marks where the text goes, e.g. https://www.google.com/search?q={query}. Without {query} the default search is used.")]
    public string SearchUrl { get; set; } = DefaultSearchUrl;

    /// <summary>Screenshots and recordings go to {CaptureFolder}\{site}\{site}_{timestamp}.{ext}.</summary>
    [Setting("Capture folder", Group = "Capture", Order = 1,
        Help = "Screenshots and recordings go to {folder}\\{site}. Screenshots use a change at once; recordings from the next launch.")]
    [PathPicker(PathKind.Folder)]
    public string CaptureFolder { get; set; } = DefaultCaptureFolder;

    /// <summary>Every saved screenshot or recording is also put on the clipboard.</summary>
    [Setting("Copy captures to the clipboard", Group = "Capture", Order = 2)]
    public bool CopyToClipboard { get; set; } = true;

    /// <summary>Screenshots open in the crop lightbox before saving; off saves the whole page at once.</summary>
    [Setting("Crop screenshots before saving", Group = "Capture", Order = 3, Help = "Off saves the whole page at once.")]
    public bool CropScreenshots { get; set; } = true;

    /// <summary>Starred pages. Unstarring marks one removed rather than deleting it (HOUSE-LAW-2).</summary>
    [SettingIgnore]
    public List<Favorite> Favorites { get; set; } = [];

    /// <summary>Pages visited, newest last. Unlike Favorites, Ctrl+H really deletes entries —
    /// clearing browsing history is the whole point of the feature, not data loss to guard
    /// against (HOUSE-LAW-2 is about business data, not a mandate to keep a forensic log of
    /// every page the user asked to forget).</summary>
    [SettingIgnore]
    public List<HistoryEntry> History { get; set; } = [];

    /// <summary>Ids of the actions under the cog that also get their own toolbar button.</summary>
    [Setting("Toolbar buttons", Group = "Toolbar", Order = 1,
        Help = "Cog actions that also get their own toolbar button: screenshot, record, autowebnav.")]
    public List<string> PinnedActions { get; set; } = ["screenshot", "record", "autowebnav"];

    /// <summary>Gives the action its own toolbar button, or takes it away.</summary>
    public void SetPinned(string id, bool pinned)
    {
        if (!pinned) PinnedActions.Remove(id);
        else if (!PinnedActions.Contains(id)) PinnedActions.Add(id);
    }

    /// <summary>Keys written by a newer version survive a save.</summary>
    [JsonExtensionData]
    [SettingIgnore]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    /// <summary>The capture folder, or Pictures\MindAttic Browser when its drive doesn't exist on this machine.</summary>
    public string ResolvedCaptureFolder()
    {
        var root = Path.GetPathRoot(CaptureFolder);
        if (!string.IsNullOrWhiteSpace(CaptureFolder) && (string.IsNullOrEmpty(root) || Directory.Exists(root))) return CaptureFolder;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "MindAttic Browser");
    }

    /// <summary>Starred pages, newest first.</summary>
    public IReadOnlyList<Favorite> ActiveFavorites() =>
        Favorites.Where(f => f.RemovedAt is null).OrderByDescending(f => f.AddedAt).ToList();

    public bool IsFavorite(string? url) => Find(url) is { RemovedAt: null };

    /// <summary>Stars <paramref name="url"/>; a page starred before gets its old entry back.</summary>
    public void Star(string url, string? title, DateTimeOffset now)
    {
        var name = string.IsNullOrWhiteSpace(title) ? url : title!.Trim();
        if (Find(url) is { } existing)
        {
            existing.RemovedAt = null;
            existing.Title = name;
            existing.AddedAt = now;
            return;
        }
        Favorites.Add(new Favorite { Url = url, Title = name, AddedAt = now });
    }

    public void Unstar(string url, DateTimeOffset now)
    {
        if (Find(url) is { RemovedAt: null } f) f.RemovedAt = now;
    }

    private Favorite? Find(string? url) =>
        url is null ? null : Favorites.FirstOrDefault(f => string.Equals(Normalize(f.Url), Normalize(url), StringComparison.OrdinalIgnoreCase));

    /// <summary>"https://a.com/" and "https://a.com" are the same page.</summary>
    private static string Normalize(string url) => url.Trim().TrimEnd('/');

    // ---------------------------------------------------------------- history

    /// <summary>Query-param names that look like secrets by URL convention even though they don't end in
    /// "...Key" the way <see cref="SettingsManifestBuilder.LooksLikeSecretName"/> expects — the bare "key"
    /// Google/Firebase sign-in redirects use (M.BRWS-T81).</summary>
    private static readonly Regex UrlSecretParamName = new("^key$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Value shapes MindAttic.Vault.Ecosystem.Tests' SecretScanner also flags, mirrored here (not
    /// referenced directly — that scanner lives in a test project the browser can't depend on) so a secret-shaped
    /// value gets redacted even under a param name that doesn't hint at it (M.BRWS-T81).</summary>
    private static readonly Regex[] SecretValueShapes =
    [
        new(@"\bsk-[A-Za-z0-9_\-]{16,}", RegexOptions.CultureInvariant),
        new(@"\bAIza[0-9A-Za-z_\-]{30,}", RegexOptions.CultureInvariant),
        new(@"\bxai-[A-Za-z0-9]{20,}", RegexOptions.CultureInvariant),
        new(@"\b(ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{30,}|\bgithub_pat_[A-Za-z0-9_]{30,}", RegexOptions.CultureInvariant),
        new(@"\bxox[abprs]-[A-Za-z0-9\-]{10,}", RegexOptions.CultureInvariant),
        new(@"\bAKIA[0-9A-Z]{16}\b", RegexOptions.CultureInvariant),
        new(@"\beyJ[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}\.[A-Za-z0-9_\-]{10,}", RegexOptions.CultureInvariant),
        new(@"\bgsk_[A-Za-z0-9]{30,}", RegexOptions.CultureInvariant),
    ];

    /// <summary>Replaces secret-looking query-param values in <paramref name="text"/> with "REDACTED" before it's
    /// persisted to history (M.BRWS-T81) — a Midjourney Google sign-in redirect's <c>apiKey=AIza...</c> is the
    /// case that found this. A param is redacted when its name looks like a secret the way MindAttic.Vault's own
    /// manifest rule does (apiKey, token, clientSecret, ...), or the bare "key" URL convention, or its value is
    /// shaped like a known provider key. <paramref name="text"/> need not be a URL — called on the title too,
    /// in case a title ever embeds one; text with no "?param=value" shape passes through unchanged.</summary>
    internal static string RedactSecrets(string text)
    {
        var questionMark = text.IndexOf('?');
        if (questionMark < 0) return text;
        var prefix = text[..questionMark];
        var rest = text[(questionMark + 1)..];
        var fragmentIndex = rest.IndexOf('#');
        var fragment = fragmentIndex < 0 ? "" : rest[fragmentIndex..];
        var query = fragmentIndex < 0 ? rest : rest[..fragmentIndex];
        if (query.Length == 0) return text;

        var parts = query.Split('&');
        var changed = false;
        for (var i = 0; i < parts.Length; i++)
        {
            var eq = parts[i].IndexOf('=');
            if (eq < 0 || eq == parts[i].Length - 1) continue;
            var name = Uri.UnescapeDataString(parts[i][..eq]);
            var value = Uri.UnescapeDataString(parts[i][(eq + 1)..]);
            var looksSecret = SettingsManifestBuilder.LooksLikeSecretName(name) || UrlSecretParamName.IsMatch(name)
                               || SecretValueShapes.Any(p => p.IsMatch(value));
            if (!looksSecret) continue;
            parts[i] = $"{parts[i][..eq]}=REDACTED";
            changed = true;
        }
        return changed ? $"{prefix}?{string.Join('&', parts)}{fragment}" : text;
    }

    public void RecordVisit(string url, string? title, DateTimeOffset now)
    {
        var safeUrl = RedactSecrets(url);
        var safeTitle = string.IsNullOrWhiteSpace(title) ? safeUrl : RedactSecrets(title!.Trim());
        History.Add(new HistoryEntry { Url = safeUrl, Title = safeTitle, VisitedAt = now });
    }

    /// <summary>History, newest first.</summary>
    public IReadOnlyList<HistoryEntry> RecentHistory() => History.OrderByDescending(h => h.VisitedAt).ToList();

    /// <summary>Widening windows Ctrl+H tries in order, each paired with the label its status
    /// line reports. Null means "no lower bound" — all of it.</summary>
    private static readonly (string Label, TimeSpan? Window)[] FlushWindows =
    [
        ("the last 15 minutes", TimeSpan.FromMinutes(15)),
        ("the last hour", TimeSpan.FromHours(1)),
        ("the last day", TimeSpan.FromDays(1)),
        ("the last week", TimeSpan.FromDays(7)),
        ("all time", null),
    ];

    /// <summary>
    /// Clears the narrowest window (15 minutes) that actually has something in it, widening to an
    /// hour, a day, a week, then everything, until one does. Repeated calls — one per Ctrl+H —
    /// work outward through the whole history a bucket at a time, ending with nothing left.
    /// </summary>
    public (int Count, string Label) FlushNextHistoryBucket(DateTimeOffset now)
    {
        foreach (var (label, window) in FlushWindows)
        {
            var matches = window is null ? History.ToList() : History.Where(h => now - h.VisitedAt <= window.Value).ToList();
            if (matches.Count == 0) continue;
            foreach (var m in matches) History.Remove(m);
            return (matches.Count, label);
        }
        return (0, "all time");
    }
}

public sealed class HistoryEntry
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTimeOffset VisitedAt { get; set; }

    /// <summary>Keys written by a newer version survive a save.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class Favorite
{
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTimeOffset AddedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }

    /// <summary>Keys written by a newer version survive a save.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

/// <summary>
/// What <see cref="BrowserSettingsStore.Change{T}"/> did. <paramref name="Value"/> is what the change returned.
/// <paramref name="SettingsRefreshed"/> says a setting edited elsewhere (MindAttic.Vault.Desktop, the other app) came in
/// with it. <paramref name="Error"/> is why the file wasn't written; the change then holds in memory and is made on the
/// file by the next one that can be saved.
/// </summary>
public sealed record SettingsChange<T>(T Value, bool SettingsRefreshed, Exception? Error);

/// <summary>
/// Loads and changes <see cref="BrowserSettings"/> via MindAttic.Vault. Several processes share the file (the WPF
/// Browser's windows and MindAttic.Browser.UiHost), so nothing is saved from memory: <see cref="Change{T}"/> makes each
/// change on the file as it is then, under a lock they all take, and copies the result back (M.BRWS-T103). Not
/// thread-safe: the WPF app calls it on the UI thread, the UiHost under its own gate.
/// </summary>
public sealed class BrowserSettingsStore(JsonSettingsStore<BrowserSettings> store)
{
    public const string AppBucket = "MindAttic.Browser";

    /// <summary>How often a file being replaced or written right now is read again, and the wait between.</summary>
    private const int ReadAttempts = 6;
    private static readonly TimeSpan ReadRetryDelay = TimeSpan.FromMilliseconds(20);

    // Changes that couldn't be saved, and titles that wait for the next save: made again on the file by the next Change.
    private readonly List<Action<BrowserSettings>> _unsaved = [];
    private readonly Dictionary<(string Url, DateTimeOffset VisitedAt), string> _titles = [];

    public BrowserSettingsStore() : this(JsonSettingsStore<BrowserSettings>.ForApp(AppBucket)) { }

    public string FilePath => store.FilePath;

    public string Directory => store.Directory;

    /// <summary>First start seeds the defaults and writes the manifest MindAttic.Vault.Desktop renders. A file that
    /// can't be read gives the defaults too, and is left as it is.</summary>
    public BrowserSettings Load()
    {
        try
        {
            using var fileLock = SettingsFileLock.Acquire(FilePath);
            return LoadOrSeed();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return LoadOrSeed(); // a folder that can't be written still starts
        }
    }

    private BrowserSettings LoadOrSeed()
    {
        // Read first: it waits out a file that is being replaced, so only one that really is missing gets seeded.
        var saved = Read().Settings;
        var seeded = store.LoadOrSeed();
        UpgradeOldDefaults(seeded);
        return saved ?? seeded;
    }

    /// <summary>
    /// Makes <paramref name="change"/> on the settings as the file has them now, saves them, and copies them into
    /// <paramref name="target"/>: what another process saved is kept, and what it removed stays removed. A file that
    /// can't be read or parsed is never written over. The change may run more than once, so it does nothing but alter
    /// the settings it is given, and says what they should become ("star this page", not "toggle the star").
    /// </summary>
    public SettingsChange<T> Change<T>(BrowserSettings target, Func<BrowserSettings, T> change)
    {
        try
        {
            using var fileLock = SettingsFileLock.Acquire(FilePath);
            for (var attempt = 1; ; attempt++)
            {
                var (saved, stamp, problem) = Read();
                if (problem is not null) throw new IOException($"{FilePath} can't be read, so it was left as it is ({problem.Message})", problem);

                BrowserSettings current;
                if (saved is null)
                {
                    // No file, or an empty one: memory has everything, the unsaved changes included.
                    current = new BrowserSettings();
                    CopyInto(current, target);
                }
                else
                {
                    current = saved;
                    MakeUnsavedChanges(current);
                }
                var refreshed = !SameSettings(target, current);
                var value = change(current);

                // MindAttic.Vault.Desktop and a hand edit don't take the lock: start over if one wrote meanwhile.
                if (Stamp() != stamp && attempt < ReadAttempts) continue;
                store.Save(current);
                _unsaved.Clear();
                _titles.Clear();
                CopyInto(target, current);
                return new SettingsChange<T>(value, refreshed, null);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _unsaved.Add(s => change(s));
            return new SettingsChange<T>(change(target), false, ex);
        }
    }

    /// <summary>
    /// Gives the newest visit to <paramref name="url"/> its title, which commonly arrives after the visit was recorded.
    /// It is saved with the next <see cref="Change{T}"/>, as a page can change its title many times a minute. False when
    /// there is no such visit or it has that title.
    /// </summary>
    public bool UpdateTitle(BrowserSettings target, string url, string title)
    {
        var safeUrl = BrowserSettings.RedactSecrets(url);
        var safeTitle = BrowserSettings.RedactSecrets(title);
        if (target.History.LastOrDefault(h => h.Url == safeUrl) is not { } entry || entry.Title == safeTitle) return false;
        entry.Title = safeTitle;
        _titles[(entry.Url, entry.VisitedAt)] = safeTitle;
        return true;
    }

    /// <summary>True while a change or a title still has to be saved.</summary>
    public bool HasUnsaved => _unsaved.Count > 0 || _titles.Count > 0;

    private void MakeUnsavedChanges(BrowserSettings settings)
    {
        foreach (var change in _unsaved) change(settings);
        foreach (var ((url, visitedAt), title) in _titles)
            if (settings.History.FindLast(h => h.Url == url && h.VisitedAt == visitedAt) is { } entry) entry.Title = title;
    }

    /// <summary>The file's write time and size; null when there is no file.</summary>
    private (DateTime, long)? Stamp()
    {
        var info = new FileInfo(store.FilePath);
        return info.Exists ? (info.LastWriteTimeUtc, info.Length) : null;
    }

    /// <summary>
    /// What the file holds, with the stamp it had then. No settings and no problem means there is no file or nothing in
    /// it; a problem means there is something that can't be read or parsed. Either is looked at a few times first, since
    /// a file being swapped or saved by an editor looks like that for a moment.
    /// </summary>
    private (BrowserSettings? Settings, (DateTime, long)? Stamp, Exception? Problem) Read()
    {
        for (var attempt = 1; ; attempt++)
        {
            (DateTime, long)? stamp = null;
            Exception? problem = null;
            try
            {
                stamp = Stamp();
                if (stamp is { Item2: > 1 })
                {
                    var saved = store.LoadStrict();
                    // LoadStrict gives the defaults for a file that has just gone, so only an unchanged one counts.
                    if (Stamp() == stamp)
                    {
                        saved.Favorites ??= [];
                        saved.History ??= [];
                        saved.PinnedActions ??= [];
                        UpgradeOldDefaults(saved);
                        return (saved, stamp, null);
                    }
                    problem = new IOException("another program keeps writing it");
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                problem = ex;
            }
            if (attempt == ReadAttempts) return (null, stamp, problem);
            Thread.Sleep(ReadRetryDelay);
        }
    }

    /// <summary>A capture folder still on the old default follows the default to its Media root; a custom one is kept.</summary>
    private static void UpgradeOldDefaults(BrowserSettings settings)
    {
        if (string.Equals(settings.CaptureFolder?.TrimEnd('\\'), BrowserSettings.OldDefaultCaptureFolder, StringComparison.OrdinalIgnoreCase))
            settings.CaptureFolder = BrowserSettings.DefaultCaptureFolder;
    }

    /// <summary>
    /// Copies what the file holds into <paramref name="target"/>: an edit saved in MindAttic.Vault.Desktop, and the
    /// visits and favorites another process saved. Returns true when a setting changed; favorites and history don't
    /// count. A file that can't be read or parsed (mid-edit, a typo in a hand edit) and a missing or empty one change
    /// nothing (M.BRWS-T31).
    /// </summary>
    public bool RefreshSettingsInto(BrowserSettings target)
    {
        if (Read().Settings is not { } saved) return false;
        MakeUnsavedChanges(saved);
        var changed = !SameSettings(target, saved);
        CopyInto(target, saved);
        return changed;
    }

    private static bool SameSettings(BrowserSettings a, BrowserSettings b) =>
        a.HomePage == b.HomePage && a.SearchUrl == b.SearchUrl && a.CaptureFolder == b.CaptureFolder
        && a.CopyToClipboard == b.CopyToClipboard && a.CropScreenshots == b.CropScreenshots
        && a.PinnedActions.SequenceEqual(b.PinnedActions);

    /// <summary>The lists are filled in place: the open window's cog menu holds a delegate bound to the PinnedActions
    /// instance (M.BRWS-T24).</summary>
    private static void CopyInto(BrowserSettings target, BrowserSettings source)
    {
        target.HomePage = source.HomePage;
        target.SearchUrl = source.SearchUrl;
        target.CaptureFolder = source.CaptureFolder;
        target.CopyToClipboard = source.CopyToClipboard;
        target.CropScreenshots = source.CropScreenshots;
        target.Extra = source.Extra;
        Fill(target.PinnedActions, source.PinnedActions);
        Fill(target.Favorites, source.Favorites);
        Fill(target.History, source.History);
    }

    private static void Fill<T>(List<T> target, List<T> source)
    {
        target.Clear();
        target.AddRange(source);
    }
}
