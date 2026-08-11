namespace PrayerApp.Models;

public static class IslamicCalendarHelper
{
    public static readonly string[] MonthNames =
    [
        "Muharram", "Safar", "Rabi' al-Awwal", "Rabi' al-Thani",
        "Jumada al-Awwal", "Jumada al-Thani", "Rajab", "Sha'ban",
        "Ramadan", "Shawwal", "Dhu al-Qi'dah", "Dhu al-Hijjah"
    ];

    public static readonly IslamicEvent[] Events =
    [
        new(1, 1,  "Islamic New Year"),
        new(1, 10, "Ashura"),
        new(3, 12, "Mawlid al-Nabi"),
        new(7, 27, "Isra' and Mi'raj"),
        new(8, 15, "Nisf Sha'ban"),
        new(9, 1,  "First Day of Ramadan"),
        new(9, 27, "Laylat al-Qadr"),
        new(10, 1, "Eid al-Fitr"),
        new(10, 2, "Eid al-Fitr (Day 2)"),
        new(10, 3, "Eid al-Fitr (Day 3)"),
        new(12, 9, "Day of Arafah"),
        new(12, 10, "Eid al-Adha"),
        new(12, 11, "Eid al-Adha (Day 2)"),
        new(12, 12, "Eid al-Adha (Day 3)"),
    ];

    public static int DaysInMonth(int month) => 30;

    public static IslamicEvent[] GetEventsForMonth(int month)
        => Events.Where(e => e.Month == month).ToArray();

    public static IslamicEvent[] GetEventsForDay(int month, int day)
        => Events.Where(e => e.Month == month && e.Day == day).ToArray();

    public static string GetMonthName(int month)
        => month >= 1 && month <= 12 ? MonthNames[month - 1] : "Unknown";

    public static (int Year, int Month, int Day) FromApiDate(string? hijriDate)
    {
        if (string.IsNullOrEmpty(hijriDate)) return (1446, 1, 1);
        var parts = hijriDate.Split(' ');
        if (parts.Length < 3) return (1446, 1, 1);
        if (int.TryParse(parts[2], out var y)
            && TryGetMonthIndex(parts[1], out var m)
            && int.TryParse(parts[0], out var d))
            return (y, m, d);
        return (1446, 1, 1);
    }

    public static bool TryGetMonthIndex(string name, out int index)
    {
        for (int i = 0; i < MonthNames.Length; i++)
        {
            if (MonthNames[i].StartsWith(name, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(MonthNames[i], StringComparison.OrdinalIgnoreCase))
            {
                index = i + 1;
                return true;
            }
        }
        index = 1;
        return false;
    }

    public static string GetHijriDate(DateTime gregorianDate, string? hijriYear = null)
    {
        // Simple approximation: use a known epoch (19 Jul 622 CE = 1 Muharram 1 AH)
        // For better accuracy, this would use a proper conversion library
        // This is a simplified calculation
        var epoch = new DateTime(622, 7, 19);
        var daysDiff = (gregorianDate - epoch).TotalDays;
        var hijriDays = daysDiff * 30 / 30; // approximate (lunar year ~354 days)
        
        var year = 1 + (int)(hijriDays / 354.37);
        var dayOfYear = (int)(hijriDays % 354.37);
        
        var month = 1 + dayOfYear / 30;
        var day = 1 + dayOfYear % 30;
        
        month = Math.Clamp(month, 1, 12);
        day = Math.Clamp(day, 1, 30);
        
        var yearStr = hijriYear ?? year.ToString();
        return $"{day} {GetMonthName(month)} {yearStr} AH";
    }
}

public record IslamicEvent(int Month, int Day, string Name);
