using System.Text;
using PrayerApp.Services;

namespace PrayerApp.Tests;

public class SettingsServiceTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    public SettingsServiceTests()
    {
        SettingsService.OverrideDirectory = _tempDir;
    }

    public void Dispose()
    {
        SettingsService.OverrideDirectory = null;
        try
        {
            Directory.Delete(_tempDir, true);
        }
        catch
        {
        }
    }

    [Fact]
    public void SaveLoad_Roundtrip_PreservesValues()
    {
        var saved = new SettingsService
        {
            Theme = "Ramadan",
            AlarmVolume = 42.5,
            ManualOverrides = new() { { "Fajr", "05:30" }, { "Dhuhr", null } },
            Use24HourFormat = false,
            AlarmEnabled = false
        };
        saved.Save();

        var loaded = new SettingsService();
        loaded.Load();

        Assert.Equal("Ramadan", loaded.Theme);
        Assert.Equal(42.5, loaded.AlarmVolume);
        Assert.Equal(2, loaded.ManualOverrides.Count);
        Assert.Equal("05:30", loaded.ManualOverrides["Fajr"]);
        Assert.Null(loaded.ManualOverrides["Dhuhr"]);
        Assert.False(loaded.Use24HourFormat);
        Assert.False(loaded.AlarmEnabled);
    }

    [Fact]
    public void Load_CorruptFile_ReturnsDefaultsWithoutThrowing()
    {
        var dir = Path.Combine(_tempDir, "PrayerApp");
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "settings.json"), [0x00, 0xFF, 0x13, 0x37, 0xAB, 0xCD]);

        var loaded = new SettingsService();
        loaded.Load();

        Assert.Equal("Dark", loaded.Theme);
        Assert.Equal(100, loaded.AlarmVolume);
        Assert.Equal(1, loaded.SchemaVersion);
        Assert.True(loaded.AlarmEnabled);
    }

    [Fact]
    public void Save_CreatesSettingsDirectory()
    {
        var settings = new SettingsService { Theme = "Light" };
        settings.Save();

        Assert.True(Directory.Exists(Path.Combine(_tempDir, "PrayerApp")));
        Assert.True(File.Exists(Path.Combine(_tempDir, "PrayerApp", "settings.json")));
    }

    [Fact]
    public void Load_MissingFile_KeepsDefaults()
    {
        var loaded = new SettingsService();
        loaded.Load();

        Assert.Equal("Dark", loaded.Theme);
        Assert.Equal(5, loaded.CalculationMethod);
    }
}
