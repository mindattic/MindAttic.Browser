using System.Diagnostics;
using System.IO;

namespace MindAttic.Browser;

/// <summary>
/// One process at a time in a settings file: whoever holds <c>settings.json.lock</c> open, which Windows frees when that
/// process ends, however it ends. A file rather than a named mutex, so an elevated process and a plain one share it.
/// The lock file stays, empty: deleting it would let two processes hold two different ones.
/// </summary>
internal static class SettingsFileLock
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(15);

    private const int SharingViolation = unchecked((int)0x80070020);

    /// <summary>Waits up to two seconds for the lock; dispose it to let go. Throws an <see cref="IOException"/> when
    /// another process keeps it that long.</summary>
    public static IDisposable Acquire(string settingsPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        var waiting = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(settingsPath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, bufferSize: 1);
            }
            catch (IOException ex) when (ex.HResult == SharingViolation && waiting.Elapsed < Patience)
            {
                Thread.Sleep(RetryDelay);
            }
        }
    }
}
