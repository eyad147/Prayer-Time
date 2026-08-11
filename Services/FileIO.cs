using System.IO;

namespace PrayerApp.Services;

/// <summary>Thread-safe, atomic file helpers used by all persistent stores.</summary>
public static class FileIO
{
    private static readonly object WriteLock = new();

    /// <summary>Writes to a temp file then atomically replaces the target
    /// (never leaves a half-written/corrupt file behind).</summary>
    public static void AtomicWrite(string path, string content)
    {
        lock (WriteLock)
        {
            var dir = Path.GetDirectoryName(path);
            if (dir != null) Directory.CreateDirectory(dir);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, content);
            File.Move(tmp, path, true);
        }
    }

    /// <summary>Safe read that never throws; returns null on missing/unreadable file.</summary>
    public static string? SafeRead(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Copies a corrupt file aside (with timestamp) before it gets overwritten.</summary>
    public static void BackupCorrupt(string path)
    {
        try
        {
            if (!File.Exists(path)) return;
            var backup = $"{path}.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Copy(path, backup, true);
        }
        catch
        {
            // Best effort
        }
    }
}
