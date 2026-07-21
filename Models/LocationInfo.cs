namespace PrayerApp.Models;

public class LocationInfo
{
    public string Status { get; set; } = "";
    public string City { get; set; } = "";
    public string Country { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public string Timezone { get; set; } = "";
    public string Query { get; set; } = "";
}
