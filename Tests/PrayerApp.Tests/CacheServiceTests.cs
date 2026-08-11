using PrayerApp.Services;

namespace PrayerApp.Tests;

public class CacheServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    public CacheServiceTests()
    {
        CacheService.OverrideDirectory = _tempDir;
    }

    public void Dispose()
    {
        CacheService.OverrideDirectory = null;
        try
        {
            Directory.Delete(_tempDir, true);
        }
        catch
        {
        }
    }

    [Fact]
    public void SaveLoad_Roundtrip_ForDate()
    {
        var date = new DateOnly(2026, 8, 3);
        const string json = """{"Fajr":"05:12"}""";

        var service = new CacheService();
        service.Save(date, json);

        var loaded = new CacheService().Load(date);
        Assert.Equal(json, loaded);
    }

    [Fact]
    public void Load_MissingDate_ReturnsNull()
    {
        var loaded = new CacheService().Load(new DateOnly(2026, 1, 1));
        Assert.Null(loaded);
    }

    [Fact]
    public void LoadLatestAvailable_ReturnsNewestPriorCacheContent()
    {
        var cacheDir = Path.Combine(_tempDir, "PrayerApp", "cache");
        Directory.CreateDirectory(cacheDir);
        File.WriteAllText(Path.Combine(cacheDir, "2026-07-31.json"), "older-content");
        File.WriteAllText(Path.Combine(cacheDir, "2026-08-01.json"), "newest-content");

        var result = new CacheService().LoadLatestAvailable(new DateOnly(2026, 8, 2));

        Assert.Equal("newest-content", result);
    }

    [Fact]
    public void LoadLatestAvailable_NoFiles_ReturnsNull()
    {
        var result = new CacheService().LoadLatestAvailable(new DateOnly(2026, 8, 1));
        Assert.Null(result);
    }

    [Fact]
    public void GetLastCachedDate_ReturnsNewestDateFile()
    {
        var cacheDir = Path.Combine(_tempDir, "PrayerApp", "cache");
        Directory.CreateDirectory(cacheDir);
        File.WriteAllText(Path.Combine(cacheDir, "2026-08-01.json"), "a");
        File.WriteAllText(Path.Combine(cacheDir, "2026-08-03.json"), "b");

        var last = new CacheService().GetLastCachedDate();

        Assert.Equal(new DateOnly(2026, 8, 3), last);
    }

    [Fact]
    public void SaveHijriMonth_LoadHijriMonth_Roundtrip()
    {
        var service = new CacheService();
        service.SaveHijriMonth(1448, 1, "hijri-payload");

        var loaded = new CacheService().LoadHijriMonth(1448, 1);
        Assert.Equal("hijri-payload", loaded);
    }
}
