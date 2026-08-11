using System.Globalization;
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

    public async Task<string?> FetchRawJsonAsync(double lat, double lon, int method = 5)
    {
        var url = $"https://api.aladhan.com/v1/timings?latitude={lat.ToString("F4", CultureInfo.InvariantCulture)}" +
                  $"&longitude={lon.ToString("F4", CultureInfo.InvariantCulture)}&method={method}";

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                return await _http.GetStringAsync(url);
            }
            catch (Exception ex)
            {
                if (attempt < 2)
                {
                    Logger.Log(ex, $"Prayer times fetch failed (attempt {attempt + 1}) — retrying");
                    await Task.Delay(1000 * (attempt + 1));
                }
                else
                {
                    Logger.Log(ex, "Prayer times fetch failed — giving up");
                }
            }
        }
        return null;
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
                if (DateOnly.TryParseExact(dateInfo.Gregorian.Date, "dd-MM-yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var gDate))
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
                    if (TimeSpan.TryParse(cleaned, System.Globalization.CultureInfo.InvariantCulture, out var ts))
                        timings.Timings[name] = ts;
                }
            }

            return timings;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to parse prayer timings");
            return null;
        }
    }

    public async Task<PrayerTimings?> FetchPrayerTimesAsync(double lat, double lon, int method = 5)
    {
        var json = await FetchRawJsonAsync(lat, lon, method);
        return json != null ? ParseTimings(json) : null;
    }

    // ====================================================================
    // ISLAMIC CALENDAR API (real Hijri dates, not 30-day assumption)
    // ====================================================================

    /// <summary>Fetches a full Hijri month (day-by-day Gregorian mapping).</summary>
    public async Task<List<PrayerApiDateInfo>?> FetchHijriMonthAsync(int year, int month, double lat, double lon, int method = 5)
    {
        var cached = App.CacheService.LoadHijriMonth(year, month);
        if (cached != null)
        {
            var parsed = TryParseHijriMonth(cached);
            if (parsed != null) return parsed;
        }

        var url = $"https://api.aladhan.com/v1/hijriCalendar/{year}/{month}" +
                  $"?latitude={lat.ToString("F4", CultureInfo.InvariantCulture)}" +
                  $"&longitude={lon.ToString("F4", CultureInfo.InvariantCulture)}&method={method}";

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var json = await _http.GetStringAsync(url);
                var days = TryParseHijriMonth(json);
                if (days != null)
                {
                    App.CacheService.SaveHijriMonth(year, month, json);
                    return days;
                }
                return null;
            }
            catch (Exception ex)
            {
                if (attempt < 2)
                {
                    Logger.Log(ex, $"Hijri calendar fetch failed (attempt {attempt + 1}) — retrying");
                    await Task.Delay(1000 * (attempt + 1));
                }
                else
                {
                    Logger.Log(ex, "Hijri calendar fetch failed — giving up");
                }
            }
        }
        return null;
    }

    private static List<PrayerApiDateInfo>? TryParseHijriMonth(string json)
    {
        try
        {
            var response = JsonSerializer.Deserialize<HijriMonthResponse>(json, JsonOptions);
            return response is { Data.Count: > 0 } ? response.Data : null;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to parse hijri calendar response");
            return null;
        }
    }

    /// <summary>Converts a Gregorian date to Hijri via the API.</summary>
    public async Task<(int Day, int Month, int Year, string MonthName)?> GToHijriAsync(DateOnly date)
    {
        try
        {
            var url = $"https://api.aladhan.com/v1/gToHijri?date={date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)}";
            var json = await _http.GetStringAsync(url);
            var response = JsonSerializer.Deserialize<ConversionResponse>(json, JsonOptions);
            var hijri = response?.Data?.Date?.Hijri;
            if (hijri == null || !int.TryParse(hijri.Day, out var day)
                || !int.TryParse(hijri.Year, out var year))
                return null;
            return (day, hijri.Month.Number, year, hijri.Month.En);
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "G→Hijri conversion failed");
            return null;
        }
    }

    /// <summary>Converts a Hijri date to Gregorian via the API.</summary>
    public async Task<DateOnly?> HijriToGregorianAsync(int day, int month, int year)
    {
        try
        {
            var url = $"https://api.aladhan.com/v1/hijriToGregorian?day={day}&month={month}&year={year}";
            var json = await _http.GetStringAsync(url);
            var response = JsonSerializer.Deserialize<ConversionResponse>(json, JsonOptions);
            var greg = response?.Data?.Date?.Gregorian?.Date;
            if (greg == null) return null;
            if (DateOnly.TryParseExact(greg, "dd-MM-yyyy", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var result))
                return result;
            return null;
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Hijri→G conversion failed");
            return null;
        }
    }

    // Calculation method names
    public static readonly (int Id, string Name)[] CalculationMethods =
    [
        (0, "Shafi (Standard)"),
        (1, "Karachi (Hanafi)"),
        (2, "ISNA"),
        (3, "Muslim World League"),
        (4, "Umm Al-Qura (Makkah)"),
        (5, "Egyptian (Default)"),
        (6, "Tehran"),
        (7, "Gulf Region"),
        (8, "Kuwait"),
        (9, "Qatar"),
        (10, "Singapore"),
        (11, "France (UOIF)"),
        (12, "Turkey (Diyanet)"),
        (13, "Russia"),
        (14, "Moonsighting Committee"),
        (15, "Dubai"),
    ];

    public static string FormatTime(TimeSpan ts, bool use24h)
    {
        if (use24h) return ts.ToString(@"hh\:mm");
        var hours = ts.Hours;
        var amPm = hours < 12 ? "AM" : "PM";
        if (hours == 0) hours = 12;
        else if (hours > 12) hours -= 12;
        return $"{hours:D2}:{ts.Minutes:D2} {amPm}";
    }
}
