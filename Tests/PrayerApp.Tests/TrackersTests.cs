using PrayerApp.Models;
using PrayerApp.Services;

namespace PrayerApp.Tests;

public class TrackersTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    public TrackersTests()
    {
        QuranReadingTracker.OverrideDirectory = _tempDir;
        TasbihTracker.OverrideDirectory = _tempDir;
        QuranBookmarkService.OverrideDirectory = _tempDir;
    }

    public void Dispose()
    {
        QuranReadingTracker.OverrideDirectory = null;
        TasbihTracker.OverrideDirectory = null;
        QuranBookmarkService.OverrideDirectory = null;
        try
        {
            Directory.Delete(_tempDir, true);
        }
        catch
        {
        }
    }

    [Fact]
    public void QuranReadingTracker_LogPages_SaveLoad_Roundtrip()
    {
        var date = new DateOnly(2026, 8, 3);
        var tracker = new QuranReadingTracker();
        tracker.LogPages(date, 20);
        Assert.Equal(20, tracker.GetDaily(date));

        var loaded = new QuranReadingTracker();
        loaded.Load();

        Assert.Equal(20, loaded.GetDaily(date));
        Assert.Equal(20, loaded.GetWeekly(date));
    }

    [Fact]
    public void QuranReadingTracker_ClampsPagesTo604()
    {
        var tracker = new QuranReadingTracker();
        tracker.LogPages(new DateOnly(2026, 8, 3), 700);
        Assert.Equal(604, tracker.GetDaily(new DateOnly(2026, 8, 3)));
    }

    [Fact]
    public void TasbihTracker_Increment_SaveLoad_Roundtrip()
    {
        var tracker = new TasbihTracker();
        tracker.Increment("SubhanAllah");
        tracker.Increment("SubhanAllah");
        tracker.Increment("Alhamdulillah");
        tracker.Save();

        var loaded = new TasbihTracker();
        loaded.Load();

        Assert.Equal(2, loaded.GetCount("SubhanAllah"));
        Assert.Equal(1, loaded.GetCount("Alhamdulillah"));
        Assert.Equal(0, loaded.GetCount("Unknown"));
    }

    [Fact]
    public void QuranBookmarkService_AddBookmark_SaveLoad_Roundtrip()
    {
        var service = new QuranBookmarkService();
        service.AddBookmark(new QuranBookmark
        {
            Label = "Ayat al-Kursi",
            Surah = 2,
            Ayah = 255,
            IsLastRead = true
        });

        var loaded = new QuranBookmarkService();
        loaded.Load();

        var bookmark = Assert.Single(loaded.Bookmarks);
        Assert.Equal("Ayat al-Kursi", bookmark.Label);
        Assert.Equal(2, bookmark.Surah);
        Assert.Equal(255, bookmark.Ayah);
        Assert.True(bookmark.IsLastRead);
    }

    [Fact]
    public void QuranBookmarkService_GetLastRead_ReturnsMarkedBookmark()
    {
        var service = new QuranBookmarkService();
        service.AddBookmark(new QuranBookmark { Label = "Old", Surah = 1, Ayah = 1, IsLastRead = false });
        service.AddBookmark(new QuranBookmark { Label = "New", Surah = 18, Ayah = 1, IsLastRead = true });

        var lastRead = service.GetLastRead();

        Assert.NotNull(lastRead);
        Assert.Equal("New", lastRead.Label);
    }
}
