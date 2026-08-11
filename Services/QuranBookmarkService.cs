using System.IO;
using System.Text.Json;
using PrayerApp.Models;

namespace PrayerApp.Services;

public class QuranBookmarkService
{
    internal static string? OverrideDirectory { get; set; }

    private static string FilePath => Path.Combine(
        OverrideDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrayerApp", "quran_bookmarks.json");

    private List<QuranBookmark> _bookmarks = [];
    private bool _dirty;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public IReadOnlyList<QuranBookmark> Bookmarks => _bookmarks.AsReadOnly();

    public void Load()
    {
        var json = FileIO.SafeRead(FilePath);
        if (json == null) return;
        try
        {
            var data = JsonSerializer.Deserialize<List<QuranBookmark>>(json, JsonOptions);
            if (data != null) _bookmarks = data;
        }
        catch
        {
            Logger.Log("Quran bookmarks corrupt — backing up and resetting.");
            FileIO.BackupCorrupt(FilePath);
            _bookmarks = [];
        }
    }

    public void Save()
    {
        if (!_dirty) return;
        try
        {
            FileIO.AtomicWrite(FilePath, JsonSerializer.Serialize(_bookmarks, JsonOptions));
            _dirty = false;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to save quran bookmarks");
        }
    }

    public void AddBookmark(QuranBookmark bookmark)
    {
        _bookmarks.Add(bookmark);
        _dirty = true;
        Save();
    }

    public void RemoveBookmark(string id)
    {
        _bookmarks.RemoveAll(b => b.Id == id);
        _dirty = true;
        Save();
    }

    public void SetLastRead(int surah, int ayah)
    {
        foreach (var b in _bookmarks)
            b.IsLastRead = false;
        _bookmarks.Add(new QuranBookmark
        {
            Label = $"Surah {surah}:{ayah}",
            Surah = surah,
            Ayah = ayah,
            IsLastRead = true,
            CreatedAt = DateTime.Now
        });
        _dirty = true;
        Save();
    }

    public QuranBookmark? GetLastRead()
    {
        return _bookmarks.LastOrDefault(b => b.IsLastRead);
    }
}
