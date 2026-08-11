using System.IO;
using System.Text.Json;

namespace PrayerApp.Services;

public class TasbihTracker
{
    internal static string? OverrideDirectory { get; set; }

    private static string FilePath => Path.Combine(
        OverrideDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "tasbih.json");

    private Dictionary<string, int> _counts = [];
    private bool _dirty;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public void Load()
    {
        var json = FileIO.SafeRead(FilePath);
        if (json == null) return;
        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, int>>(json, JsonOptions);
            if (data != null) _counts = data;
        }
        catch
        {
            Logger.Log("Tasbih log corrupt — backing up and resetting.");
            FileIO.BackupCorrupt(FilePath);
            _counts = [];
        }
    }

    public void Save()
    {
        if (!_dirty) return;
        try
        {
            FileIO.AtomicWrite(FilePath, JsonSerializer.Serialize(_counts, JsonOptions));
            _dirty = false;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to save tasbih log");
        }
    }

    public int GetCount(string name)
        => _counts.TryGetValue(name, out var c) ? c : 0;

    public void Increment(string name)
    {
        _counts.TryGetValue(name, out var c);
        _counts[name] = c + 1;
        _dirty = true;
    }

    public void Reset(string name)
    {
        _counts.Remove(name);
        _dirty = true;
    }

    public Dictionary<string, int> GetAll()
        => new(_counts);

    public static string[] DefaultNames { get; } =
        ["SubhanAllah", "Alhamdulillah", "Allahu Akbar", "La ilaha illa Allah", "Astaghfirullah"];
}
