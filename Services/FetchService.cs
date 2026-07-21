using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using PrayerApp.Models;

namespace PrayerApp.Services;

public class FetchService
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public FetchService(HttpClient http)
    {
        _http = http;
    }

    public async Task<string?> FetchRawJsonAsync(double lat, double lon)
    {
        try
        {
            var url = $"https://api.aladhan.com/v1/timings?latitude={lat}&longitude={lon}&method=5";
            return await _http.GetStringAsync(url);
        }
        catch
        {
            return null;
        }
    }

    public PrayerTimings? ParseTimings(string json)
    {
        try
        {
            var response = JsonSerializer.Deserialize<PrayerApiResponse>(json, JsonOptions);
            if (response?.Data?.Timings == null || response.Data.Timings.Count == 0)
                return null;

            var timings = new PrayerTimings();
            var dateInfo = response.Data.Date;

            if (dateInfo != null)
            {
                if (DateOnly.TryParseExact(dateInfo.Gregorian.Date, "dd-MM-yyyy", out var gDate))
                    timings.Date = gDate;
                else
                    timings.Date = DateOnly.FromDateTime(DateTime.Today);

                if (dateInfo.Hijri != null)
                {
                    timings.HijriDate = $"{dateInfo.Hijri.Day} {dateInfo.Hijri.Month.En} {dateInfo.Hijri.Year}";
                    timings.HijriMonth = dateInfo.Hijri.Month.En;
                    timings.HijriYear = dateInfo.Hijri.Year;
                }
            }

            var prayerNames = new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" };
            foreach (var name in prayerNames)
            {
                if (response.Data.Timings.TryGetValue(name, out var timeStr))
                {
                    var cleaned = timeStr.Split(' ')[0];
                    if (TimeSpan.TryParse(cleaned, out var ts))
                        timings.Timings[name] = ts;
                }
            }

            return timings;
        }
        catch
        {
            return null;
        }
    }

    public async Task<PrayerTimings?> FetchPrayerTimesAsync(double lat, double lon)
    {
        var json = await FetchRawJsonAsync(lat, lon);
        return json != null ? ParseTimings(json) : null;
    }
}
