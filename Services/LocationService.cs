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
        try
        {
            var result = await _http.GetFromJsonAsync<LocationInfo>("http://ip-api.com/json/");
            return result?.Status == "success" ? result : null;
        }
        catch
        {
            return null;
        }
    }
}
