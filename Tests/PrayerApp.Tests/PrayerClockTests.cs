using PrayerApp.Models;
using PrayerApp.Services;

namespace PrayerApp.Tests;

public class PrayerClockTests
{
    private static List<PrayerItemViewModel> CreateItems()
    {
        return
        [
            new PrayerItemViewModel("Fajr", "05:12", new TimeSpan(5, 12, 0)),
            new PrayerItemViewModel("Dhuhr", "12:30", new TimeSpan(12, 30, 0)),
            new PrayerItemViewModel("Asr", "15:45", new TimeSpan(15, 45, 0)),
            new PrayerItemViewModel("Maghrib", "18:20", new TimeSpan(18, 20, 0)),
            new PrayerItemViewModel("Isha", "19:50", new TimeSpan(19, 50, 0))
        ];
    }

    [Fact]
    public void GetNextPrayer_MidDay_SelectsDhuhrWithRemaining()
    {
        var items = CreateItems();
        var now = new TimeSpan(12, 0, 0);

        var (next, remaining) = PrayerClock.GetNextPrayer(items, now);

        Assert.Equal("Dhuhr", next?.Name);
        Assert.Equal(new TimeSpan(0, 30, 0), remaining);
    }

    [Fact]
    public void GetNextPrayer_MidDay_SetsIsNextOnDhuhr()
    {
        var items = CreateItems();
        PrayerClock.GetNextPrayer(items, new TimeSpan(12, 0, 0));

        Assert.True(items[1].IsNext);
        Assert.False(items[0].IsNext);
        Assert.False(items[2].IsNext);
        Assert.True(items[0].IsPast);
        Assert.False(items[1].IsPast);
    }

    [Fact]
    public void GetNextPrayer_AfterLastPrayer_RollsOverToFajr()
    {
        var items = CreateItems();
        var now = new TimeSpan(23, 0, 0);

        var (next, remaining) = PrayerClock.GetNextPrayer(items, now);

        Assert.Equal("Fajr", next?.Name);
        Assert.True(next?.IsNext);
        Assert.All(items, i => Assert.True(i.IsPast));
        Assert.Equal(new TimeSpan(6, 12, 0), remaining);
    }

    [Fact]
    public void GetNextPrayer_ExactlyAtPrayerTime_ThatPrayerIsPast()
    {
        var items = CreateItems();

        var (next, remaining) = PrayerClock.GetNextPrayer(items, new TimeSpan(12, 30, 0));

        Assert.Equal("Asr", next?.Name);
        Assert.Equal(new TimeSpan(3, 15, 0), remaining);
        Assert.True(next?.IsNext);
        Assert.True(items[1].IsPast);
    }

    [Fact]
    public void GetNextPrayer_EmptyList_ReturnsNullAndZero()
    {
        var (next, remaining) = PrayerClock.GetNextPrayer([], new TimeSpan(12, 0, 0));

        Assert.Null(next);
        Assert.Equal(TimeSpan.Zero, remaining);
    }
}
