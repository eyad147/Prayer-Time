using System.IO;
using System.Text.Json;

namespace PrayerApp.Services;

public class TasbihTracker
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "tasbih.json");

    private Dictionary<string, int> _counts = [];
    private bool _dirty;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var json = File.ReadAllText(FilePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, int>>(json, JsonOptions);
            if (data != null) _counts = data;
        }
        catch
        {
            _counts = [];
        }
    }

    public void Save()
    {
        if (!_dirty) return;
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (dir != null) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(_counts, JsonOptions);
            File.WriteAllText(FilePath, json);
            _dirty = false;
        }
        catch { }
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
