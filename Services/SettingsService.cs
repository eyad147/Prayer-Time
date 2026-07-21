using System.IO;
using System.Text.Json;

namespace PrayerApp.Services;

public class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "settings.json");

    public string Theme { get; set; } = "Dark";
    public double Latitude { get; set; } = 30.0444;
    public double Longitude { get; set; } = 31.2357;
    public string? ManualCity { get; set; }
    public bool StartMinimized { get; set; }
    public bool AutoDetectLocation { get; set; } = true;

    // Widget
    public bool WidgetEnabled { get; set; }
    public string WidgetMode { get; set; } = "Compact";
    public double WidgetOpacity { get; set; } = 0.9;
    public double WidgetX { get; set; } = -1;
    public double WidgetY { get; set; } = -1;

    // Alarms
    public bool AlarmEnabled { get; set; } = true;
    public string AlarmSound { get; set; } = "built-in";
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
    public bool RunAtStartup { get; set; }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            var json = File.ReadAllText(SettingsPath);
            var loaded = JsonSerializer.Deserialize<SettingsService>(json, JsonOptions);
            if (loaded == null) return;

            Theme = loaded.Theme;
            Latitude = loaded.Latitude;
            Longitude = loaded.Longitude;
            ManualCity = loaded.ManualCity;
            StartMinimized = loaded.StartMinimized;
            AutoDetectLocation = loaded.AutoDetectLocation;
            WidgetEnabled = loaded.WidgetEnabled;
            WidgetMode = loaded.WidgetMode;
            WidgetOpacity = loaded.WidgetOpacity;
            WidgetX = loaded.WidgetX;
            WidgetY = loaded.WidgetY;
            AlarmEnabled = loaded.AlarmEnabled;
            AlarmSound = loaded.AlarmSound;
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
            RunAtStartup = loaded.RunAtStartup;
        }
        catch
        {
            // Use defaults
        }
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath);
            if (dir != null) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Silently fail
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
        catch
        {
            // Silently fail
        }
    }
}
