using System.IO;
using System.Text.Json;

namespace PrayerApp.Services;

public class QuranReadingTracker
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "quran_log.json");

    private Dictionary<string, int> _log = [];
    private bool _dirty;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var json = File.ReadAllText(FilePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, int>>(json, JsonOptions);
            if (data != null) _log = data;
        }
        catch
        {
            _log = [];
        }
    }

    public void Save()
    {
        if (!_dirty) return;
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (dir != null) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(_log, JsonOptions);
            File.WriteAllText(FilePath, json);
            _dirty = false;
        }
        catch
        {
            // Silently fail
        }
    }

    public void LogPages(DateOnly date, int pages)
    {
        var key = date.ToString("yyyy-MM-dd");
        if (pages <= 0)
            _log.Remove(key);
        else
            _log[key] = Math.Min(pages, 604);
        _dirty = true;
        Save();
    }

    public int GetDaily(DateOnly date)
    {
        var key = date.ToString("yyyy-MM-dd");
        return _log.TryGetValue(key, out var p) ? p : 0;
    }

    public int GetWeekly(DateOnly date)
    {
        var total = 0;
        var start = date.AddDays(-(int)date.DayOfWeek);
        for (int i = 0; i < 7; i++)
            total += GetDaily(start.AddDays(i));
        return total;
    }

    public int GetMonthly(int year, int month)
    {
        var total = 0;
        var days = DateTime.DaysInMonth(year, month);
        for (int d = 1; d <= days; d++)
            total += GetDaily(new DateOnly(year, month, d));
        return total;
    }

    public int GetTotal()
    {
        return _log.Values.Sum();
    }

    public int GetJuz()
    {
        return GetTotal() / 20;
    }

    public int GetStreak()
    {
        var streak = 0;
        var day = DateOnly.FromDateTime(DateTime.Today);

        while (GetDaily(day) > 0)
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }

    public int GetMaxStreak()
    {
        var dates = _log.Keys
            .Select(k => DateOnly.TryParseExact(k, "yyyy-MM-dd", out var d) ? d : (DateOnly?)null)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .OrderByDescending(d => d)
            .ToList();

        if (dates.Count == 0) return 0;

        var maxStreak = 1;
        var currentStreak = 1;

        for (int i = 0; i < dates.Count - 1; i++)
        {
            if ((dates[i].DayNumber - dates[i + 1].DayNumber) == 1)
            {
                currentStreak++;
                if (currentStreak > maxStreak)
                    maxStreak = currentStreak;
            }
            else
            {
                currentStreak = 1;
            }
        }

        return maxStreak;
    }

    public IEnumerable<(DateOnly Date, int Pages)> GetRecentEntries(int count = 14)
    {
        return _log
            .Select(kv => (Date: DateOnly.TryParseExact(kv.Key, "yyyy-MM-dd", out var d) ? d : DateOnly.MinValue, kv.Value))
            .Where(x => x.Date != DateOnly.MinValue)
            .OrderByDescending(x => x.Date)
            .Take(count);
    }
}
