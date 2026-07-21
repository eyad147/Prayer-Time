namespace PrayerApp.Models;

public class PrayerTimings
{
    public DateOnly Date { get; set; }
    public string HijriDate { get; set; } = "";
    public string HijriMonth { get; set; } = "";
    public string HijriYear { get; set; } = "";
    public Dictionary<string, TimeSpan> Timings { get; set; } = new();
}
