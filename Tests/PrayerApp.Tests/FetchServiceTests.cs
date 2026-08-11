using PrayerApp.Services;

namespace PrayerApp.Tests;

public class FetchServiceTests
{
    private const string SampleJson = """
        {
          "code": 200,
          "status": "OK",
          "data": {
            "timings": {
              "Fajr": "05:12 (EET)",
              "Sunrise": "06:20 (EET)",
              "Dhuhr": "12:30 (EET)",
              "Asr": "15:45 (EET)",
              "Maghrib": "18:20 (EET)",
              "Isha": "19:50 (EET)"
            },
            "date": {
              "readable": "03 Aug 2026",
              "timestamp": "1785772800",
              "gregorian": {
                "date": "03-08-2026",
                "format": "DD-MM-YYYY",
                "day": "03",
                "year": "2026",
                "month": { "number": 8, "en": "August" }
              },
              "hijri": {
                "date": "20-01-1448",
                "format": "DD-MM-YYYY",
                "day": "20",
                "year": "1448",
                "month": { "number": 1, "en": "Muharram" }
              }
            }
          }
        }
        """;

    [Fact]
    public void ParseTimings_ValidJson_ParsesTimesAndDates()
    {
        var service = new FetchService(new HttpClient());
        var parsed = service.ParseTimings(SampleJson);

        Assert.NotNull(parsed);
        Assert.Equal(new TimeSpan(5, 12, 0), parsed!.Timings["Fajr"]);
        Assert.Equal(new TimeSpan(12, 30, 0), parsed.Timings["Dhuhr"]);
        Assert.Equal(new TimeSpan(18, 20, 0), parsed.Timings["Maghrib"]);
        Assert.Equal(new TimeSpan(19, 50, 0), parsed.Timings["Isha"]);
        Assert.Equal(new DateOnly(2026, 8, 3), parsed.Date);
        Assert.Equal("Muharram", parsed.HijriMonth);
        Assert.Equal("1448", parsed.HijriYear);
        Assert.Equal("20 Muharram 1448", parsed.HijriDate);
    }

    [Fact]
    public void ParseTimings_MissingNames_AreSkipped()
    {
        var json = """{"data":{"timings":{"Fajr":"05:12 (EET)"},"date":{"gregorian":{"date":"03-08-2026"},"hijri":{"day":"20","month":{"en":"Muharram"},"year":"1448"}}}}""";
        var service = new FetchService(new HttpClient());

        var parsed = service.ParseTimings(json);

        Assert.NotNull(parsed);
        Assert.Equal(new TimeSpan(5, 12, 0), parsed!.Timings["Fajr"]);
        Assert.False(parsed.Timings.ContainsKey("Isha"));
    }

    [Fact]
    public void ParseTimings_MalformedJson_ReturnsNull()
    {
        var service = new FetchService(new HttpClient());

        var parsed = service.ParseTimings("this is not json {{{");

        Assert.Null(parsed);
    }

    [Fact]
    public void ParseTimings_EmptyTimings_ReturnsNull()
    {
        var json = """{"code":200,"data":{"timings":{},"date":{"gregorian":{"date":"03-08-2026"}}}}""";
        var service = new FetchService(new HttpClient());

        var parsed = service.ParseTimings(json);

        Assert.Null(parsed);
    }
}
