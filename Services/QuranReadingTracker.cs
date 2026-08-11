using System.IO;
using System.Linq;
using System.Text.Json;

namespace PrayerApp.Services;

public class QuranReadingTracker
{
    internal static string? OverrideDirectory { get; set; }

    private static string FilePath => Path.Combine(
        OverrideDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "quran_log.json");

    private static string TimeFilePath => Path.Combine(
        OverrideDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "quran_time_log.json");

    private Dictionary<string, int> _log = [];
    private Dictionary<string, int> _timeLog = [];
    private bool _dirty;
    private bool _timeDirty;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public void Load()
    {
        var json = FileIO.SafeRead(FilePath);
        if (json != null)
        {
            try
            {
                var data = JsonSerializer.Deserialize<Dictionary<string, int>>(json, JsonOptions);
                if (data != null) _log = data;
            }
            catch
            {
                Logger.Log("Quran log corrupt — backing up and resetting.");
                FileIO.BackupCorrupt(FilePath);
                _log = [];
            }
        }
        var timeJson = FileIO.SafeRead(TimeFilePath);
        if (timeJson != null)
        {
            try
            {
                var data = JsonSerializer.Deserialize<Dictionary<string, int>>(timeJson, JsonOptions);
                if (data != null) _timeLog = data;
            }
            catch
            {
                Logger.Log("Quran time log corrupt — backing up and resetting.");
                FileIO.BackupCorrupt(TimeFilePath);
                _timeLog = [];
            }
        }
    }

    public void Save()
    {
        try
        {
            if (_dirty)
            {
                FileIO.AtomicWrite(FilePath, JsonSerializer.Serialize(_log, JsonOptions));
                _dirty = false;
            }
            if (_timeDirty)
            {
                FileIO.AtomicWrite(TimeFilePath, JsonSerializer.Serialize(_timeLog, JsonOptions));
                _timeDirty = false;
            }
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to save quran log");
        }
    }

    public void LogPages(DateOnly date, int pages)
    {
        var key = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (pages <= 0)
            _log.Remove(key);
        else
            _log[key] = Math.Min(pages, 604);
        _dirty = true;
        Save();
    }

    public void LogMinutes(DateOnly date, int minutes)
    {
        if (minutes <= 0) return;
        var key = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        _timeLog[key] = (_timeLog.TryGetValue(key, out var existing) ? existing : 0) + minutes;
        _timeDirty = true;
        Save();
    }

    public int GetMinutes(DateOnly date)
    {
        var key = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        return _timeLog.TryGetValue(key, out var m) ? m : 0;
    }

    public int GetDaily(DateOnly date)
    {
        var key = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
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

    public int GetTotal() => _log.Values.Sum();

    public int GetJuz() => GetTotal() / 20;

    public int GetKhatmCount()
    {
        var total = GetTotal();
        return total / 604; // 604 pages = 1 complete Quran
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

    public string ExportToCsv()
    {
        var lines = new List<string> { "Date,Pages,Minutes" };
        var dates = _log.Keys.Union(_timeLog.Keys)
            .Distinct()
            .OrderBy(k => k)
            .ToList();

        foreach (var key in dates)
        {
            var pages = _log.TryGetValue(key, out var p) ? p : 0;
            var mins = _timeLog.TryGetValue(key, out var m) ? m : 0;
            lines.Add($"{key},{pages},{mins}");
        }

        var csv = string.Join(Environment.NewLine, lines);
        var exportPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            $"quran_log_{DateTime.Now:yyyy-MM-dd}.csv");
        FileIO.AtomicWrite(exportPath, csv);
        return exportPath;
    }

    public (int[] Pages, int[] Minutes) GetWeeklyArrays(int weeks = 4)
    {
        var pages = new int[weeks];
        var minutes = new int[weeks];
        var today = DateOnly.FromDateTime(DateTime.Today);

        for (int w = 0; w < weeks; w++)
        {
            var weekStart = today.AddDays(-(int)today.DayOfWeek - (w * 7));
            for (int d = 0; d < 7; d++)
            {
                var date = weekStart.AddDays(d);
                pages[w] += GetDaily(date);
                minutes[w] += GetMinutes(date);
            }
        }

        return (pages, minutes);
    }
}
