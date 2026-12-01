using System.IO;
using MindAttic.Vault.Paths;
using NUnit.Framework;

namespace MindAttic.Browser.Tests;

/// <summary>M.BRWS-T10: the Browser writes to the standalone MindAttic.Log.db Vault assigns it. This assembly's
/// <see cref="TestVaultRoots"/> redirects the roaming root to a temp folder for every test, so <see cref="BrowserLog.Start"/>
/// (which resolves <see cref="VaultPaths.LoggingDbPath"/> the same way the real app does) never touches the real log.</summary>
[NonParallelizable]
public class BrowserLogTests
{
    [Test]
    public void Start_writes_the_log_under_the_test_sandbox_root()
    {
        var roamingRoot = Environment.GetEnvironmentVariable(VaultPaths.RoamingRootEnvVar);
        Assert.That(roamingRoot, Is.Not.Null.And.Not.Empty, "TestVaultRoots should have redirected the roaming root");

        var previousLogger = Serilog.Log.Logger;
        try
        {
            BrowserLog.Start();
            BrowserLog.For("Test").Information("hello from a Browser test");
        }
        finally
        {
            BrowserLog.Stop();
            Serilog.Log.Logger = previousLogger;
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }

        var dbPath = VaultPaths.LoggingDbPath(BrowserLog.Application);
        Assert.That(dbPath, Does.StartWith(roamingRoot!));
        Assert.That(File.Exists(dbPath), Is.True);
    }
}
