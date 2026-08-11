using System.IO;
using System.Text.Json;
using PrayerApp.Models;

namespace PrayerApp.Services;

public class SettingsService
{
    // Test override (set via InternalsVisibleTo); null = real user data dir
    internal static string? OverrideDirectory { get; set; }

    private static string SettingsPath => Path.Combine(
        OverrideDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "settings.json");

    /// <summary>Schema version for future migrations. Bump and add migration
    /// steps in <see cref="Migrate"/> when the persisted shape changes.</summary>
    public int SchemaVersion { get; set; } = 1;

    public string Theme { get; set; } = "Dark";
    public double Latitude { get; set; } = 30.0444;
    public double Longitude { get; set; } = 31.2357;
    public string? ManualCity { get; set; }
    public bool StartMinimized { get; set; }
    public bool AutoDetectLocation { get; set; } = true;

    // Calculation method
    public int CalculationMethod { get; set; } = 5;

    // Manual time overrides (prayer name -> "HH:mm" or null)
    public Dictionary<string, string?> ManualOverrides { get; set; } = [];

    // Time format
    public bool Use24HourFormat { get; set; } = true;

    // Pre-prayer notification (minutes before each prayer, 0 = disabled)
    public int PreNotificationMinutes { get; set; } = 0;

    // Widget — type selector: "Prayer" or "Clock"
    public string WidgetType { get; set; } = "Prayer";
    public bool WidgetEnabled { get; set; }

    // Prayer Widget
    public string WidgetMode { get; set; } = "Compact";
    public double WidgetOpacity { get; set; } = 0.9;
    public double WidgetX { get; set; } = -1;
    public double WidgetY { get; set; } = -1;
    public bool WidgetLocked { get; set; }
    public bool WidgetAlwaysOnTop { get; set; } = true;

    // Clock Widget
    public string ClockStyle { get; set; } = "Digital";
    public double ClockOpacity { get; set; } = 0.9;
    public double ClockX { get; set; } = -1;
    public double ClockY { get; set; } = -1;
    public bool ClockLocked { get; set; }
    public bool ClockAlwaysOnTop { get; set; }
    public bool ClockDesktopDocked { get; set; } = true;
    public bool ClockClickThrough { get; set; }

    // UI
    public string AccentColor { get; set; } = "Default";
    public double FontScale { get; set; } = 1.0;
    public bool TouchMode { get; set; }

    // Alarms
    public bool AlarmEnabled { get; set; } = true;
    public string AlarmSound { get; set; } = "built-in";
    public double AlarmVolume { get; set; } = 100;
    public bool FajrWakeUpMode { get; set; }
    public bool AlarmFadeIn { get; set; }
    public bool FajrAlarm { get; set; } = true;
    public int FajrOffset { get; set; }
    public bool DhuhrAlarm { get; set; } = true;
    public int DhuhrOffset { get; set; }
    public bool AsrAlarm { get; set; } = true;
    public int AsrOffset { get; set; }
    public bool MaghribAlarm { get; set; } = true;
    public int MaghribOffset { get; set; }
    public bool IshaAlarm { get; set; } = true;
    public int IshaOffset { get; set; }

    // Azkar
    public bool ShowAzkar { get; set; }
    public int AzkarInterval { get; set; } = 30;
    public int AzkarDismissTimeout { get; set; } = 15;

    // Other
    public bool ShowCalendar { get; set; }
    public bool ShowQuranLog { get; set; }
    public bool ShowDailyAyah { get; set; }
    public int QuranDailyGoal { get; set; } = 5;
    public string Language { get; set; } = "en";
    public bool RunAtStartup { get; set; }
    public List<SavedLocation> SavedLocations { get; set; } = [];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public void Load()
    {
        var json = FileIO.SafeRead(SettingsPath);
        if (json == null) return;

        SettingsService? loaded;
        try
        {
            loaded = JsonSerializer.Deserialize<SettingsService>(json, JsonOptions);
        }
        catch
        {
            Logger.Log("Settings file corrupt — backing up and using defaults.");
            FileIO.BackupCorrupt(SettingsPath);
            return;
        }

        if (loaded == null) return;
        Migrate(loaded);

        Theme = loaded.Theme;
        Latitude = loaded.Latitude;
        Longitude = loaded.Longitude;
        ManualCity = loaded.ManualCity;
        StartMinimized = loaded.StartMinimized;
        AutoDetectLocation = loaded.AutoDetectLocation;
        CalculationMethod = loaded.CalculationMethod;
        ManualOverrides = loaded.ManualOverrides ?? [];
        Use24HourFormat = loaded.Use24HourFormat;
        PreNotificationMinutes = loaded.PreNotificationMinutes;
        WidgetType = loaded.WidgetType ?? "Prayer";
        WidgetEnabled = loaded.WidgetEnabled;
        WidgetMode = loaded.WidgetMode;
        WidgetOpacity = loaded.WidgetOpacity;
        WidgetX = loaded.WidgetX;
        WidgetY = loaded.WidgetY;
        WidgetLocked = loaded.WidgetLocked;
        WidgetAlwaysOnTop = loaded.WidgetAlwaysOnTop;
        ClockStyle = loaded.ClockStyle ?? "Digital";
        ClockOpacity = loaded.ClockOpacity;
        ClockX = loaded.ClockX;
        ClockY = loaded.ClockY;
        ClockLocked = loaded.ClockLocked;
        ClockAlwaysOnTop = loaded.ClockAlwaysOnTop;
        ClockDesktopDocked = loaded.ClockDesktopDocked;
        ClockClickThrough = loaded.ClockClickThrough;
        AlarmEnabled = loaded.AlarmEnabled;
        AlarmSound = loaded.AlarmSound;
        AlarmVolume = loaded.AlarmVolume;
        FajrWakeUpMode = loaded.FajrWakeUpMode;
        AlarmFadeIn = loaded.AlarmFadeIn;
        FajrAlarm = loaded.FajrAlarm;
        FajrOffset = loaded.FajrOffset;
        DhuhrAlarm = loaded.DhuhrAlarm;
        DhuhrOffset = loaded.DhuhrOffset;
        AsrAlarm = loaded.AsrAlarm;
        AsrOffset = loaded.AsrOffset;
        MaghribAlarm = loaded.MaghribAlarm;
        MaghribOffset = loaded.MaghribOffset;
        IshaAlarm = loaded.IshaAlarm;
        IshaOffset = loaded.IshaOffset;
        ShowAzkar = loaded.ShowAzkar;
        AzkarInterval = loaded.AzkarInterval;
        AzkarDismissTimeout = loaded.AzkarDismissTimeout;
        ShowCalendar = loaded.ShowCalendar;
        ShowQuranLog = loaded.ShowQuranLog;
        ShowDailyAyah = loaded.ShowDailyAyah;
        QuranDailyGoal = loaded.QuranDailyGoal;
        Language = loaded.Language;
        AccentColor = loaded.AccentColor;
        FontScale = loaded.FontScale;
        TouchMode = loaded.TouchMode;
        SavedLocations = loaded.SavedLocations ?? [];
        RunAtStartup = loaded.RunAtStartup;
    }

    /// <summary>Migration scaffold: upgrade older settings files to the
    /// current <see cref="SchemaVersion"/> before the values are applied.</summary>
    private static void Migrate(SettingsService loaded)
    {
        if (loaded.SchemaVersion >= 1) return;

        // v0 → v1: no breaking changes yet; default field values fill gaps.
        loaded.SchemaVersion = 1;
    }

    public void Save()
    {
        try
        {
            FileIO.AtomicWrite(SettingsPath, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to save settings");
        }
    }

    public void ApplyStartupRegistry()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key == null) return;

            if (RunAtStartup)
            {
                var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (exePath != null)
                    key.SetValue("PrayerApp", $"\"{exePath}\"");
            }
            else
            {
                if (key.GetValue("PrayerApp") != null)
                    key.DeleteValue("PrayerApp");
            }
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to apply startup registry");
        }
    }
}
