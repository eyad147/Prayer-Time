using System.IO;

namespace PrayerApp.Services;

public class CacheService
{
    internal static string? OverrideDirectory { get; set; }

    private static string CacheDir => Path.Combine(
        OverrideDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "cache");

    public string? Load(DateOnly date)
    {
        var path = GetPath(date);
        var json = FileIO.SafeRead(path);
        if (json == null && File.Exists(path))
        {
            Logger.Log($"Prayer cache for {date:yyyy-MM-dd} was corrupt; backing up and ignoring.");
            FileIO.BackupCorrupt(path);
        }
        return json;
    }

    public void Save(DateOnly date, string json)
    {
        try
        {
            FileIO.AtomicWrite(GetPath(date), json);
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to save prayer cache");
        }
    }

    public string? LoadHijriMonth(int year, int month)
    {
        var path = GetHijriPath(year, month);
        var json = FileIO.SafeRead(path);
        if (json == null && File.Exists(path))
        {
            Logger.Log($"Hijri cache for {year}-{month} was corrupt; backing up and ignoring.");
            FileIO.BackupCorrupt(path);
        }
        return json;
    }

    public void SaveHijriMonth(int year, int month, string json)
    {
        try
        {
            FileIO.AtomicWrite(GetHijriPath(year, month), json);
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to save hijri cache");
        }
    }

    /// <summary>Most recent cached day (date-only filenames).</summary>
    public DateOnly? GetLastCachedDate()
    {
        try
        {
            var files = Directory.GetFiles(CacheDir, "????-??-??.json");
            if (files.Length == 0) return null;
            var last = files.OrderByDescending(f => f).First();
            var name = Path.GetFileNameWithoutExtension(last);
            if (DateOnly.TryParseExact(name, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var date))
                return date;
            return null;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to get last cached date");
            return null;
        }
    }

    /// <summary>
    /// Loads the newest available cached timings at or before <paramref name="date"/>
    /// (used as an offline fallback when today's fetch fails).
    /// </summary>
    public string? LoadLatestAvailable(DateOnly date)
    {
        try
        {
            if (!Directory.Exists(CacheDir)) return null;
            var candidates = new List<(DateOnly Date, string Path)>();
            foreach (var file in Directory.GetFiles(CacheDir, "????-??-??.json"))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (DateOnly.TryParseExact(name, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var d))
                    candidates.Add((d, file));
            }
            foreach (var (d, file) in candidates.Where(c => c.Date <= date).OrderByDescending(c => c.Date))
            {
                var json = FileIO.SafeRead(file);
                if (json != null) return json;
            }
            return null;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to load latest available fallback cache");
            return null;
        }
    }

    private static string GetPath(DateOnly date)
        => Path.Combine(CacheDir, $"{date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}.json");

    private static string GetHijriPath(int year, int month)
        => Path.Combine(CacheDir, $"hijri-{year}-{month:D2}.json");
}
