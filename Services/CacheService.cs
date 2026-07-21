using System.IO;

namespace PrayerApp.Services;

public class CacheService
{
    private static readonly string CacheDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "cache");

    public string? Load(DateOnly date)
    {
        var path = GetPath(date);
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch
        {
            return null;
        }
    }

    public void Save(DateOnly date, string json)
    {
        try
        {
            Directory.CreateDirectory(CacheDir);
            File.WriteAllText(GetPath(date), json);
        }
        catch
        {
            // Silently fail
        }
    }

    public DateOnly? GetLastCachedDate()
    {
        try
        {
            if (!Directory.Exists(CacheDir)) return null;
            var files = Directory.GetFiles(CacheDir, "*.json");
            if (files.Length == 0) return null;
            var last = files.OrderByDescending(f => f).First();
            var name = Path.GetFileNameWithoutExtension(last);
            if (DateOnly.TryParseExact(name, "yyyy-MM-dd", out var date))
                return date;
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static string GetPath(DateOnly date)
        => Path.Combine(CacheDir, $"{date:yyyy-MM-dd}.json");
}
