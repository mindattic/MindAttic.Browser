namespace MindAttic.Browser.UiHost;

/// <summary>
/// Brings in edits made to the settings file by MindAttic Vault and the WPF Browser without a restart: the WPF
/// window's watcher and its 300 ms debounce. Saves the last titles when the host stops.
/// </summary>
public sealed class SettingsWatcher(BrowserSettingsStore store, BrowserModel model, TimeProvider time, ILogger<SettingsWatcher> logger)
    : IHostedService, IDisposable
{
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(300);

    private FileSystemWatcher? watcher;
    private ITimer? debounce;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        debounce = time.CreateTimer(_ => Refresh(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        try
        {
            Directory.CreateDirectory(store.Directory);
            watcher = new FileSystemWatcher(store.Directory, Path.GetFileName(store.FilePath))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime,
            };
            watcher.Changed += (_, _) => Soon();
            watcher.Created += (_, _) => Soon();
            watcher.Renamed += (_, _) => Soon();
            // Changes may have been missed, so look at the file.
            watcher.Error += (_, e) => { logger.LogWarning(e.GetException(), "The settings watcher missed changes"); Soon(); };
            watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The settings file can't be watched; edits made elsewhere show after the next change here");
        }
        // An edit made between the model's load and the watcher's start.
        Soon();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        model.SaveTitles();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        watcher?.Dispose();
        debounce?.Dispose();
    }

    private void Soon() => debounce?.Change(Debounce, Timeout.InfiniteTimeSpan);

    private void Refresh()
    {
        try
        {
            model.Refresh();
        }
        catch (Exception ex)
        {
            // On a timer's thread, where an exception would end the process.
            logger.LogError(ex, "Could not take in the settings file");
        }
    }
}
