using MindAttic.Log;
using MindAttic.Log.Extensions;
using MindAttic.Vault.Paths;
using Serilog;
using Serilog.Core;

namespace MindAttic.Browser;

/// <summary>
/// MindAttic.Log, the workspace's one logging schema: the Browser writes to the standalone
/// <c>MindAttic.Log.db</c> Vault assigns it, tagged with its <c>Component</c> ("Browser"): startup,
/// data-changing user actions (favorites, history clears, saved captures), failures and unhandled
/// exceptions. Tests redirect <see cref="VaultPaths"/>'s roaming root to a temp folder (see
/// <c>TestVaultRoots</c>), so <see cref="Start"/> never touches the real log there. Browse it with
/// MindAttic.Log.Reader.
/// </summary>
internal static class BrowserLog
{
    public const string Application = "MindAttic.Browser";

    /// <summary>Points the static <see cref="Serilog.Log"/> at MindAttic.Log, tagging entries with the
    /// Browser's Component. Call once, at startup.</summary>
    public static void Start() =>
        Serilog.Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.WithProperty("Component", "Browser")
            .WriteToMindAtticLog(new MindAtticLogOptions
            {
                Application = Application,
                DbPath = VaultPaths.LoggingDbPath(Application),
            })
            .CreateLogger();

    /// <summary>A logger whose entries land in the log's Category column as <paramref name="category"/>.</summary>
    public static ILogger For(string category) => Serilog.Log.ForContext(Constants.SourceContextPropertyName, category);

    /// <summary>Flushes and closes the log; call once, at exit.</summary>
    public static void Stop() => Serilog.Log.CloseAndFlush();
}
