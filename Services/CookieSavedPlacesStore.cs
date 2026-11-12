using System.Text.Json;
using Mausam.Models;

namespace Mausam.Services;

public interface ISavedPlacesStore
{
    IReadOnlyList<GeoPlace> List(HttpContext http);
    void Save(HttpContext http, GeoPlace place);
    void Remove(HttpContext http, double lat, double lon);
    bool Contains(HttpContext http, double lat, double lon);
}

public sealed class CookieSavedPlacesStore : ISavedPlacesStore
{
    private const string CookieName = "mausam_places";

    public IReadOnlyList<GeoPlace> List(HttpContext http) => Read(http);

    public void Save(HttpContext http, GeoPlace place)
    {
        var list = Read(http).Where(p => !Same(p, place.Latitude, place.Longitude)).ToList();
        list.Insert(0, place);
        Write(http, list.Take(8).ToList());
    }

    public void Remove(HttpContext http, double lat, double lon)
    {
        Write(http, Read(http).Where(p => !Same(p, lat, lon)).ToList());
    }

    public bool Contains(HttpContext http, double lat, double lon) =>
        Read(http).Any(p => Same(p, lat, lon));

    private static List<GeoPlace> Read(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue(CookieName, out var raw) || string.IsNullOrWhiteSpace(raw))
            return [];
        try
        {
            return JsonSerializer.Deserialize<List<GeoPlace>>(Uri.UnescapeDataString(raw)) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static void Write(HttpContext http, List<GeoPlace> places)
    {
        var json = Uri.EscapeDataString(JsonSerializer.Serialize(places));
        http.Response.Cookies.Append(CookieName, json, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            HttpOnly = false,
            IsEssential = true,
            SameSite = SameSiteMode.Lax
        });
    }

    private static bool Same(GeoPlace p, double lat, double lon) =>
        Math.Abs(p.Latitude - lat) < 0.01 && Math.Abs(p.Longitude - lon) < 0.01;
}
