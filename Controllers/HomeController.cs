using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Mausam.Models;
using Mausam.Services;

namespace Mausam.Controllers;

public class HomeController : Controller
{
    private static readonly GeoPlace[] Featured =
    [
        new("Delhi", "Delhi, India", 28.6139, 77.2090, "India", "Delhi", 16_000_000),
        new("Mumbai", "Mumbai, India", 19.0760, 72.8777, "India", "Maharashtra", 12_000_000),
        new("Chennai", "Chennai, India", 13.0827, 80.2707, "India", "Tamil Nadu", 7_000_000),
        new("London", "London, United Kingdom", 51.5074, -0.1278, "United Kingdom", "England", 9_000_000),
        new("New York", "New York, United States", 40.7128, -74.0060, "United States", "New York", 8_000_000),
        new("Sydney", "Sydney, Australia", -33.8688, 151.2093, "Australia", "New South Wales", 5_000_000)
    ];

    private readonly IWeatherGateway _weather;
    private readonly ISavedPlacesStore _saved;
    private readonly PlacesService _places;
    private readonly IMemoryCache _cache;

    public HomeController(
        IWeatherGateway weather,
        ISavedPlacesStore saved,
        PlacesService places,
        IMemoryCache cache)
    {
        _weather = weather;
        _saved = saved;
        _places = places;
        _cache = cache;
    }

    public async Task<IActionResult> Index(string? q, CancellationToken ct)
    {
        IReadOnlyList<GeoPlace> results = [];
        if (!string.IsNullOrWhiteSpace(q))
            results = await _weather.SearchAsync(q, ct);

        return View(new HomeViewModel
        {
            Query = q,
            Featured = Featured,
            SavedPlaces = _saved.List(HttpContext),
            SearchResults = results
        });
    }

    public async Task<IActionResult> Dashboard(string? q, double? lat, double? lon, string? name, CancellationToken ct)
    {
        GeoPlace? place = null;
        if (lat is not null && lon is not null)
        {
            place = new GeoPlace(name ?? "Selected location", name ?? "Selected location", lat.Value, lon.Value, null, null, 0);
        }
        else if (!string.IsNullOrWhiteSpace(q))
        {
            var hits = await _weather.SearchAsync(q, ct);
            place = hits.FirstOrDefault();
        }

        place ??= Featured[0];

        var model = await _weather.BuildDashboardAsync(place.Latitude, place.Longitude, place.Name, ct);
        if (model is null)
            return View("Unavailable", place);

        model.Place = model.Place with
        {
            Name = string.IsNullOrWhiteSpace(name) ? model.Place.Name : name,
            DisplayName = PreferDisplay(place.DisplayName, model.Place.DisplayName)
        };
        model.SavedPlaces = _saved.List(HttpContext);
        model.IsSaved = _saved.Contains(HttpContext, model.Place.Latitude, model.Place.Longitude);

        // NEW: suggest places to visit whenever a best outdoor day exists
        model.OutingPlaces = new();
        if (model.Days.Any())
        {
            var plat = model.Place.Latitude;
            var plon = model.Place.Longitude;
            var key = $"places:{Math.Round(plat, 2)}:{Math.Round(plon, 2)}";
            try
            {
                model.OutingPlaces = await _cache.GetOrCreateAsync(key, async e =>
                {
                    e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
                    return await _places.GetNearbyAsync(plat, plon);
                }) ?? new();
            }
            catch
            {
                // Places are a bonus; never break the dashboard if the lookup fails.
                model.OutingPlaces = new();
            }
        }

        ViewData["Title"] = model.Place.Name;
        return View(model);
    }

    private static string PreferDisplay(string requested, string resolved)
    {
        if (string.IsNullOrWhiteSpace(requested) || requested == "Selected location")
            return resolved;
        if (resolved.Length > requested.Length && resolved.Contains(','))
            return resolved;
        return requested.Contains(',') ? requested : (string.IsNullOrWhiteSpace(resolved) ? requested : resolved);
    }

    [HttpGet]
    public async Task<IActionResult> Suggest(string? q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return Json(Array.Empty<object>());
        var hits = await _weather.SearchAsync(q, ct);
        return Json(hits.Select(p => new
        {
            p.Name,
            p.DisplayName,
            p.Latitude,
            p.Longitude,
            p.Country
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SavePlace(string name, string displayName, double lat, double lon, string? country)
    {
        _saved.Save(HttpContext, new GeoPlace(name, displayName, lat, lon, country, null, 0));
        return RedirectToAction(nameof(Dashboard), new { lat, lon, name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemovePlace(double lat, double lon, string name)
    {
        _saved.Remove(HttpContext, lat, lon);
        return RedirectToAction(nameof(Dashboard), new { lat, lon, name });
    }

    public async Task<IActionResult> Compare(
        double? latA, double? lonA, string? nameA,
        double? latB, double? lonB, string? nameB,
        CancellationToken ct)
    {
        var leftPlace = ResolvePlace(latA, lonA, nameA, Featured[0]);
        var rightPlace = ResolvePlace(latB, lonB, nameB, Featured[3]);
        if (Math.Abs(leftPlace.Latitude - rightPlace.Latitude) < 0.01 &&
            Math.Abs(leftPlace.Longitude - rightPlace.Longitude) < 0.01)
            rightPlace = Featured.First(p => p.Name != leftPlace.Name);

        var leftTask = _weather.BuildDashboardAsync(leftPlace.Latitude, leftPlace.Longitude, leftPlace.Name, ct);
        var rightTask = _weather.BuildDashboardAsync(rightPlace.Latitude, rightPlace.Longitude, rightPlace.Name, ct);
        await Task.WhenAll(leftTask, rightTask);

        var left = await leftTask;
        var right = await rightTask;
        if (left is null || right is null)
            return View("Unavailable", leftPlace);

        StampPlace(left, leftPlace);
        StampPlace(right, rightPlace);
        ViewData["Title"] = $"{left.Place.Name} vs {right.Place.Name}";
        return View(new CompareViewModel
        {
            Left = left,
            Right = right,
            Choices = Featured
        });
    }

    private static GeoPlace ResolvePlace(double? lat, double? lon, string? name, GeoPlace fallback)
    {
        if (lat is not null && lon is not null)
            return new GeoPlace(name ?? "Selected location", name ?? "Selected location", lat.Value, lon.Value, null, null, 0);
        return fallback;
    }

    private static void StampPlace(DashboardViewModel model, GeoPlace requested)
    {
        model.Place = model.Place with
        {
            Name = string.IsNullOrWhiteSpace(requested.Name) ? model.Place.Name : requested.Name,
            DisplayName = PreferDisplay(requested.DisplayName, model.Place.DisplayName)
        };
    }

    public IActionResult About() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
