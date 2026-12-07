using System.Net.Http.Json;
using System.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Mausam.Models;

namespace Mausam.Services;

public interface IWeatherGateway
{
    Task<IReadOnlyList<GeoPlace>> SearchAsync(string query, CancellationToken ct = default);
    Task<DashboardViewModel?> BuildDashboardAsync(double lat, double lon, string? fallbackName, CancellationToken ct = default);
}

public sealed class OpenMeteoGateway : IWeatherGateway
{
    private readonly HttpClient _http;
    private readonly IAdviceEngine _advice;
    private readonly ITideEstimator _tides;
    private readonly IMemoryCache _cache;
    private readonly ILogger<OpenMeteoGateway> _logger;

    public OpenMeteoGateway(
        HttpClient http,
        IAdviceEngine advice,
        ITideEstimator tides,
        IMemoryCache cache,
        ILogger<OpenMeteoGateway> logger)
    {
        _http = http;
        _advice = advice;
        _tides = tides;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyList<GeoPlace>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var key = "geo:" + query.Trim().ToLowerInvariant();
        if (_cache.TryGetValue(key, out IReadOnlyList<GeoPlace>? cached) && cached is not null)
            return cached;
        try
        {
            var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(query)}&count=8&language=en&format=json";
            var data = await _http.GetFromJsonAsync<GeoSearchResponse>(url, ct);
            var list = (data?.Results ?? [])
                .Select(h => new GeoPlace(
                    h.Name,
                    FormatDisplay(h.Name, h.Admin1, h.Country),
                    h.Latitude,
                    h.Longitude,
                    h.Country,
                    h.Admin1,
                    h.Population ?? 0))
                .ToList();
            _cache.Set(key, (IReadOnlyList<GeoPlace>)list, TimeSpan.FromMinutes(30));
            return list;
        }
        catch
        {
            return [];
        }
    }

    public async Task<DashboardViewModel?> BuildDashboardAsync(double lat, double lon, string? fallbackName, CancellationToken ct = default)
    {
        var cacheKey = $"dash:{lat:F2}:{lon:F2}:{fallbackName}";
        if (_cache.TryGetValue(cacheKey, out DashboardViewModel? cached) && cached is not null)
            return CloneDashboard(cached);
        var forecastUrl =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat:F4}&longitude={lon:F4}" +
            "&current=temperature_2m,relative_humidity_2m,apparent_temperature,precipitation,weather_code,cloud_cover,pressure_msl,wind_speed_10m,wind_direction_10m,wind_gusts_10m,uv_index,visibility,is_day" +
            "&hourly=temperature_2m,relative_humidity_2m,apparent_temperature,precipitation_probability,precipitation,weather_code,visibility,wind_speed_10m,wind_direction_10m,cloud_cover,uv_index,soil_moisture_0_to_1cm,soil_temperature_0cm" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,uv_index_max,precipitation_sum,precipitation_probability_max,wind_speed_10m_max" +
            "&timezone=auto&forecast_days=14&wind_speed_unit=kmh&precipitation_unit=mm";

        var airUrl =
            $"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={lat:F4}&longitude={lon:F4}" +
            "&current=us_aqi,european_aqi,pm10,pm2_5,ozone,nitrogen_dioxide,alder_pollen,birch_pollen,grass_pollen,mugwort_pollen,olive_pollen,ragweed_pollen" +
            "&timezone=auto";

        var marineUrl =
            $"https://marine-api.open-meteo.com/v1/marine?latitude={lat:F4}&longitude={lon:F4}" +
            "&current=wave_height,wave_direction,wave_period,sea_surface_temperature&timezone=auto";

        var forecastTask = SafeGet<ForecastResponse>(forecastUrl, ct);
        var airTask = SafeGet<AirResponse>(airUrl, ct);
        var marineTask = SafeGet<MarineResponse>(marineUrl, ct);

        await Task.WhenAll(forecastTask, airTask, marineTask);

        var forecast = await forecastTask;
        if (forecast?.Current is null || forecast.Daily is null || forecast.Hourly is null)
            return null;

        // The dashboard already has the selected coordinates and display name. Do not
        // make a fourth, sequential geocoding request just to render the same place.
        GeoHit? geo = null;
        var place = new GeoPlace(
            geo?.Name ?? fallbackName ?? "Selected location",
            FormatDisplay(geo?.Name ?? fallbackName ?? "Selected location", geo?.Admin1, geo?.Country),
            lat,
            lon,
            geo?.Country,
            geo?.Admin1,
            geo?.Population ?? 0);

        var current = MapCurrent(forecast.Current);
        var hours = MapHours(forecast.Hourly);
        var days = MapDays(forecast.Daily);
        var air = MapAir(await airTask);
        var marine = MapMarine(await marineTask);
        var tides = _tides.Estimate(lat, lon, DateTimeOffset.Now, days.FirstOrDefault()?.Sunrise.Offset ?? TimeSpan.Zero);

        var model = new DashboardViewModel
        {
            Place = place,
            Timezone = forecast.Timezone ?? "local",
            Current = current,
            Air = air,
            Marine = marine,
            Hours = hours,
            Days = days,
            Tides = tides
        };

        _advice.Apply(model);
        _cache.Set(cacheKey, model, TimeSpan.FromMinutes(10));
        return CloneDashboard(model);
    }

    private static DashboardViewModel CloneDashboard(DashboardViewModel src) => new()
    {
        Place = src.Place,
        Timezone = src.Timezone,
        Current = src.Current,
        Air = src.Air,
        Marine = src.Marine,
        Hours = src.Hours,
        NextHours = src.NextHours,
        HourlyOutlook = src.HourlyOutlook,
        Days = src.Days,
        Tides = src.Tides,
        Health = src.Health,
        Fitness = src.Fitness,
        Travel = src.Travel,
        Family = src.Family,
        Garden = src.Garden,
        Commute = src.Commute,
        Events = src.Events,
        Alerts = src.Alerts,
        WindCardinal = src.WindCardinal
    };

    private async Task<T?> SafeGet<T>(string url, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                using var response = await _http.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode)
                {
                    if ((int)response.StatusCode == 429 && attempt < 2)
                    {
                        var retryAfter = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2);
                        var delay = TimeSpan.FromSeconds(Math.Clamp(retryAfter.TotalSeconds, 1, 5));
                        _logger.LogWarning(
                            "Open-Meteo rate-limited {Endpoint}; retrying in {DelayMs} ms",
                            GetEndpoint(url), delay.TotalMilliseconds);
                        await Task.Delay(delay, ct);
                        continue;
                    }

                    _logger.LogWarning(
                        "Open-Meteo returned HTTP {StatusCode} after {ElapsedMs} ms for {Endpoint}",
                        response.StatusCode, stopwatch.ElapsedMilliseconds, GetEndpoint(url));
                    return default;
                }

                var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
                _logger.LogInformation(
                    "Open-Meteo request completed in {ElapsedMs} ms for {Endpoint}",
                    stopwatch.ElapsedMilliseconds, GetEndpoint(url));
                return result;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "Open-Meteo request was cancelled after {ElapsedMs} ms for {Endpoint}",
                    stopwatch.ElapsedMilliseconds, GetEndpoint(url));
                return default;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Open-Meteo request failed after {ElapsedMs} ms for {Endpoint}",
                    stopwatch.ElapsedMilliseconds, GetEndpoint(url));
                return default;
            }
        }

        return default;
    }

    private static string GetEndpoint(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            ? uri.Host + uri.AbsolutePath
            : "unknown";
    }

    private static CurrentWeather MapCurrent(ForecastCurrent c)
    {
        var isDay = c.IsDay == 1;
        var (label, icon) = WeatherCodes.Describe(c.WeatherCode, isDay);
        var observed = DateTimeOffset.TryParse(c.Time, out var t) ? t : DateTimeOffset.Now;
        return new CurrentWeather(
            observed,
            c.Temperature,
            c.FeelsLike,
            c.Humidity,
            c.Precipitation,
            c.WeatherCode,
            label,
            icon,
            c.CloudCover,
            c.Pressure,
            c.WindSpeed,
            c.WindDirection,
            c.WindGusts,
            c.UvIndex,
            Math.Round(c.Visibility / 1000.0, 1),
            isDay);
    }

    private static List<HourPoint> MapHours(ForecastHourly h)
    {
        var list = new List<HourPoint>();
        var n = h.Time.Count;
        for (var i = 0; i < n; i++)
        {
            if (!DateTimeOffset.TryParse(h.Time[i], out var time)) continue;
            var temp = h.Temperature.ElementAtOrDefault(i) ?? 0;
            list.Add(new HourPoint(
                time,
                temp,
                h.Humidity.ElementAtOrDefault(i) ?? 0,
                h.PrecipChance.ElementAtOrDefault(i) ?? 0,
                h.Precipitation.ElementAtOrDefault(i) ?? 0,
                h.Wind.ElementAtOrDefault(i) ?? 0,
                h.Uv.ElementAtOrDefault(i) ?? 0,
                Math.Round((h.Visibility.ElementAtOrDefault(i) ?? 0) / 1000.0, 1),
                h.SoilMoisture.ElementAtOrDefault(i),
                h.SoilTemp.ElementAtOrDefault(i),
                h.WeatherCode.ElementAtOrDefault(i) ?? 0,
                h.FeelsLike.ElementAtOrDefault(i) ?? temp,
                h.WindDir.ElementAtOrDefault(i) ?? 0,
                h.Cloud.ElementAtOrDefault(i) ?? 0));
        }
        return list;
    }

    private static List<DayForecast> MapDays(ForecastDaily d)
    {
        var list = new List<DayForecast>();
        for (var i = 0; i < d.Time.Count; i++)
        {
            if (!DateOnly.TryParse(d.Time[i], out var date)) continue;
            var code = d.WeatherCode.ElementAtOrDefault(i) ?? 0;
            var (label, icon) = WeatherCodes.Describe(code);
            DateTimeOffset.TryParse(d.Sunrise.ElementAtOrDefault(i), out var sunrise);
            DateTimeOffset.TryParse(d.Sunset.ElementAtOrDefault(i), out var sunset);
            list.Add(new DayForecast(
                date,
                code,
                label,
                icon,
                d.Max.ElementAtOrDefault(i) ?? 0,
                d.Min.ElementAtOrDefault(i) ?? 0,
                sunrise,
                sunset,
                d.UvMax.ElementAtOrDefault(i) ?? 0,
                d.Precip.ElementAtOrDefault(i) ?? 0,
                d.PrecipChance.ElementAtOrDefault(i) ?? 0,
                d.WindMax.ElementAtOrDefault(i) ?? 0));
        }
        return list;
    }

    private static AirQualityNow MapAir(AirResponse? air)
    {
        var c = air?.Current;
        var us = (int)Math.Round(c?.UsAqi ?? 0);
        var (label, advice) = us switch
        {
            <= 50 => ("Good", "Air is healthy for outdoor activity."),
            <= 100 => ("Moderate", "Sensitive groups should ease long outdoor exposure."),
            <= 150 => ("Unhealthy for sensitive groups", "People with asthma or allergies should limit outdoor time."),
            <= 200 => ("Unhealthy", "Reduce outdoor exertion; consider a mask."),
            <= 300 => ("Very unhealthy", "Stay indoors if you can."),
            _ => ("Hazardous", "Avoid outdoor activity.")
        };
        var pollens = new[] { c?.Alder, c?.Birch, c?.Grass, c?.Mugwort, c?.Olive, c?.Ragweed };
        var combined = pollens.Where(p => p.HasValue).Select(p => p!.Value).DefaultIfEmpty(0).Max();
        var pollenLabel = combined switch
        {
            <= 0 => "No report / very low",
            < 20 => "Low",
            < 50 => "Moderate",
            < 100 => "High",
            _ => "Very high"
        };
        return new AirQualityNow(
            us, label, advice,
            (int)Math.Round(c?.EuropeanAqi ?? 0),
            Math.Round(c?.Pm25 ?? 0, 1),
            Math.Round(c?.Pm10 ?? 0, 1),
            Math.Round(c?.Ozone ?? 0, 1),
            Math.Round(c?.No2 ?? 0, 1),
            c?.Alder, c?.Birch, c?.Grass, c?.Mugwort, c?.Olive, c?.Ragweed,
            combined, pollenLabel);
    }

    private static MarineNow MapMarine(MarineResponse? marine)
    {
        var c = marine?.Current;
        var has = c?.WaveHeight is not null || c?.WaterTemp is not null;
        var wave = c?.WaveHeight;
        var surf = wave switch
        {
            null => "Inland / no marine data",
            < 0.5 => "Flat — easy swimming",
            < 1.2 => "Gentle chop — good for families",
            < 2.2 => "Rideable waves — intermediate surf",
            _ => "Heavy sea — experienced surfers only"
        };
        var safety = wave switch
        {
            null => "This location is likely inland. Beach tools still show nearest marine estimate when available.",
            < 1.5 => "Generally safe beach conditions. Watch flags and local lifeguards.",
            < 3 => "Choppy. Rip currents possible — stay close to shore.",
            _ => "Dangerous surf. Avoid swimming."
        };
        return new MarineNow(has, c?.WaveHeight, c?.WavePeriod, c?.WaveDirection, c?.WaterTemp, surf, safety);
    }

    private static string FormatDisplay(string name, string? admin, string? country)
    {
        var parts = new[] { name, admin, country }.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct();
        return string.Join(", ", parts);
    }
}
