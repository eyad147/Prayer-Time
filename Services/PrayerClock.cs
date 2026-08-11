using PrayerApp.Models;

namespace PrayerApp.Services;

/// <summary>Shared "next prayer" computation used by MainWindow and the Widget.</summary>
public static class PrayerClock
{
    /// <summary>Marks past/next items and returns the next prayer with time remaining.</summary>
    public static (PrayerItemViewModel? Next, TimeSpan Remaining) GetNextPrayer(
        IEnumerable<PrayerItemViewModel> items, TimeSpan now)
    {
        PrayerItemViewModel? next = null;
        foreach (var item in items)
        {
            item.IsPast = item.TimeOfDay <= now;
            item.IsNext = false;
            if (!item.IsPast && next == null)
                next = item;
        }

        next ??= items.FirstOrDefault();
        if (next == null)
            return (null, TimeSpan.Zero);

        next.IsNext = true;
        var remaining = next.TimeOfDay >= now
            ? next.TimeOfDay - now
            : next.TimeOfDay.Add(TimeSpan.FromHours(24)) - now;
        return (next, remaining);
    }
}
