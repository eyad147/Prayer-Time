namespace PrayerApp.Models;

public class PrayerApiResponse
{
    public int Code { get; set; }
    public string Status { get; set; } = "";
    public PrayerApiData Data { get; set; } = new();
}

public class PrayerApiData
{
    public Dictionary<string, string> Timings { get; set; } = new();
    public PrayerApiDateInfo Date { get; set; } = new();
}

public class PrayerApiDateInfo
{
    public string Readable { get; set; } = "";
    public string Timestamp { get; set; } = "";
    public PrayerApiCalendar Gregorian { get; set; } = new();
    public PrayerApiCalendar Hijri { get; set; } = new();
}

public class PrayerApiCalendar
{
    public string Date { get; set; } = "";
    public string Format { get; set; } = "";
    public string Day { get; set; } = "";
    public string Year { get; set; } = "";
    public PrayerApiMonth Month { get; set; } = new();
    public PrayerApiWeekday Weekday { get; set; } = new();
}

public class PrayerApiMonth
{
    public int Number { get; set; }
    public string En { get; set; } = "";
}

public class PrayerApiWeekday
{
    public string En { get; set; } = "";
}

/// <summary>Response shape of /v1/hijriCalendar/{y}/{m} (Data is one item per day).</summary>
public class HijriMonthResponse
{
    public int Code { get; set; }
    public string Status { get; set; } = "";
    public List<PrayerApiDateInfo> Data { get; set; } = [];
}

/// <summary>Response shape of /v1/gToHijri and /v1/hijriToGregorian.</summary>
public class ConversionResponse
{
    public int Code { get; set; }
    public string Status { get; set; } = "";
    public ConversionData Data { get; set; } = new();
}

public class ConversionData
{
    public PrayerApiDateInfo Date { get; set; } = new();
}

