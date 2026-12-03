using System.Globalization;
using System.Text.Json;

namespace Mausam.Services;

public record Place(string Name, string Type, double Lat, double Lon);

public class PlacesService
{
    private readonly HttpClient _http;
    public PlacesService(HttpClient http)
    {
        _http = http;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("MausamApp/1.0");
    }

    public async Task<List<Place>> GetNearbyAsync(double lat, double lon, int radius = 25000)
    {
        var la = lat.ToString(CultureInfo.InvariantCulture);
        var lo = lon.ToString(CultureInfo.InvariantCulture);
        var a = $"(around:{radius},{la},{lo})";
        var q = "[out:json][timeout:20];(" +
                $"nwr[\"tourism\"~\"attraction|museum|zoo|viewpoint\"]{a};" +
                $"nwr[\"leisure\"~\"park|garden|nature_reserve\"]{a};" +
                $"nwr[\"historic\"]{a};);out center 60;";

        var res = await _http.PostAsync("https://overpass-api.de/api/interpreter",
            new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("data", q) }));
        if (!res.IsSuccessStatusCode) return new();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var list = new List<Place>();
        foreach (var e in doc.RootElement.GetProperty("elements").EnumerateArray())
        {
            if (!e.TryGetProperty("tags", out var t) || !t.TryGetProperty("name", out var n)) continue;
            double pLat = e.TryGetProperty("lat", out var x) ? x.GetDouble() : e.GetProperty("center").GetProperty("lat").GetDouble();
            double pLon = e.TryGetProperty("lon", out var y) ? y.GetDouble() : e.GetProperty("center").GetProperty("lon").GetDouble();
            string type = t.TryGetProperty("tourism", out var tt) ? tt.GetString()!
                        : t.TryGetProperty("leisure", out var lt) ? lt.GetString()!
                        : "historic";
            list.Add(new Place(n.GetString()!, type, pLat, pLon));
        }
        return list.DistinctBy(p => p.Name).Take(6).ToList();
    }
}