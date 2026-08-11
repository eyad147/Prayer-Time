using System.IO;

namespace PrayerApp.Services;

/// <summary>Minimal rotating file logger at %LOCALAPPDATA%\PrayerApp\logs\app.log.</summary>
public static class Logger
{
    private static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "logs");
    private static readonly string LogPath = Path.Combine(LogDir, "app.log");
    private static readonly object Gate = new();
    private const long MaxBytes = 512 * 1024;

    public static void Log(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDir);
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > MaxBytes)
                    File.Move(LogPath, LogPath + ".old", true);
                File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never break the app
        }
    }

    public static void Log(Exception ex, string context)
        => Log($"{context}: {ex.GetType().Name}: {ex.Message}");
}
