using System.Net.Http;
using System.Net.Http.Json;
using PrayerApp.Models;

namespace PrayerApp.Services;

public class LocationService
{
    private readonly HttpClient _http;

    public LocationService(HttpClient http)
    {
        _http = http;
    }

    public async Task<LocationInfo?> DetectLocationAsync()
    {
        var urls = new[] { "https://ip-api.com/json/", "http://ip-api.com/json/" };
        foreach (var url in urls)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var result = await _http.GetFromJsonAsync<LocationInfo>(url, cts.Token);
                if (result?.Status == "success") return result;
            }
            catch (Exception ex)
            {
                Logger.Log(ex, $"Location detection failed via {url}");
            }
        }
        return null;
    }
}
