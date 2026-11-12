using System.Text.Json.Serialization;

namespace Mausam.Services;

public sealed class GeoSearchResponse
{
    [JsonPropertyName("results")]
    public List<GeoHit>? Results { get; set; }
}

public sealed class GeoHit
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("latitude")] public double Latitude { get; set; }
    [JsonPropertyName("longitude")] public double Longitude { get; set; }
    [JsonPropertyName("country")] public string? Country { get; set; }
    [JsonPropertyName("admin1")] public string? Admin1 { get; set; }
    [JsonPropertyName("population")] public int? Population { get; set; }
    [JsonPropertyName("timezone")] public string? Timezone { get; set; }
}

public sealed class ForecastResponse
{
    [JsonPropertyName("timezone")] public string? Timezone { get; set; }
    [JsonPropertyName("current")] public ForecastCurrent? Current { get; set; }
    [JsonPropertyName("hourly")] public ForecastHourly? Hourly { get; set; }
    [JsonPropertyName("daily")] public ForecastDaily? Daily { get; set; }
}

public sealed class ForecastCurrent
{
    [JsonPropertyName("time")] public string Time { get; set; } = "";
    [JsonPropertyName("temperature_2m")] public double Temperature { get; set; }
    [JsonPropertyName("relative_humidity_2m")] public int Humidity { get; set; }
    [JsonPropertyName("apparent_temperature")] public double FeelsLike { get; set; }
    [JsonPropertyName("precipitation")] public double Precipitation { get; set; }
    [JsonPropertyName("weather_code")] public int WeatherCode { get; set; }
    [JsonPropertyName("cloud_cover")] public int CloudCover { get; set; }
    [JsonPropertyName("pressure_msl")] public double Pressure { get; set; }
    [JsonPropertyName("wind_speed_10m")] public double WindSpeed { get; set; }
    [JsonPropertyName("wind_direction_10m")] public int WindDirection { get; set; }
    [JsonPropertyName("wind_gusts_10m")] public double WindGusts { get; set; }
    [JsonPropertyName("uv_index")] public double UvIndex { get; set; }
    [JsonPropertyName("visibility")] public double Visibility { get; set; }
    [JsonPropertyName("is_day")] public int IsDay { get; set; }
}

public sealed class ForecastHourly
{
    [JsonPropertyName("time")] public List<string> Time { get; set; } = [];
    [JsonPropertyName("temperature_2m")] public List<double?> Temperature { get; set; } = [];
    [JsonPropertyName("relative_humidity_2m")] public List<int?> Humidity { get; set; } = [];
    [JsonPropertyName("apparent_temperature")] public List<double?> FeelsLike { get; set; } = [];
    [JsonPropertyName("precipitation_probability")] public List<int?> PrecipChance { get; set; } = [];
    [JsonPropertyName("precipitation")] public List<double?> Precipitation { get; set; } = [];
    [JsonPropertyName("weather_code")] public List<int?> WeatherCode { get; set; } = [];
    [JsonPropertyName("visibility")] public List<double?> Visibility { get; set; } = [];
    [JsonPropertyName("wind_speed_10m")] public List<double?> Wind { get; set; } = [];
    [JsonPropertyName("wind_direction_10m")] public List<int?> WindDir { get; set; } = [];
    [JsonPropertyName("cloud_cover")] public List<int?> Cloud { get; set; } = [];
    [JsonPropertyName("uv_index")] public List<double?> Uv { get; set; } = [];
    [JsonPropertyName("soil_moisture_0_to_1cm")] public List<double?> SoilMoisture { get; set; } = [];
    [JsonPropertyName("soil_temperature_0cm")] public List<double?> SoilTemp { get; set; } = [];
}

public sealed class ForecastDaily
{
    [JsonPropertyName("time")] public List<string> Time { get; set; } = [];
    [JsonPropertyName("weather_code")] public List<int?> WeatherCode { get; set; } = [];
    [JsonPropertyName("temperature_2m_max")] public List<double?> Max { get; set; } = [];
    [JsonPropertyName("temperature_2m_min")] public List<double?> Min { get; set; } = [];
    [JsonPropertyName("sunrise")] public List<string> Sunrise { get; set; } = [];
    [JsonPropertyName("sunset")] public List<string> Sunset { get; set; } = [];
    [JsonPropertyName("uv_index_max")] public List<double?> UvMax { get; set; } = [];
    [JsonPropertyName("precipitation_sum")] public List<double?> Precip { get; set; } = [];
    [JsonPropertyName("precipitation_probability_max")] public List<int?> PrecipChance { get; set; } = [];
    [JsonPropertyName("wind_speed_10m_max")] public List<double?> WindMax { get; set; } = [];
}

public sealed class AirResponse
{
    [JsonPropertyName("current")] public AirCurrent? Current { get; set; }
}

public sealed class AirCurrent
{
    [JsonPropertyName("us_aqi")] public double? UsAqi { get; set; }
    [JsonPropertyName("european_aqi")] public double? EuropeanAqi { get; set; }
    [JsonPropertyName("pm2_5")] public double? Pm25 { get; set; }
    [JsonPropertyName("pm10")] public double? Pm10 { get; set; }
    [JsonPropertyName("ozone")] public double? Ozone { get; set; }
    [JsonPropertyName("nitrogen_dioxide")] public double? No2 { get; set; }
    [JsonPropertyName("alder_pollen")] public double? Alder { get; set; }
    [JsonPropertyName("birch_pollen")] public double? Birch { get; set; }
    [JsonPropertyName("grass_pollen")] public double? Grass { get; set; }
    [JsonPropertyName("mugwort_pollen")] public double? Mugwort { get; set; }
    [JsonPropertyName("olive_pollen")] public double? Olive { get; set; }
    [JsonPropertyName("ragweed_pollen")] public double? Ragweed { get; set; }
}

public sealed class MarineResponse
{
    [JsonPropertyName("current")] public MarineCurrent? Current { get; set; }
}

public sealed class MarineCurrent
{
    [JsonPropertyName("wave_height")] public double? WaveHeight { get; set; }
    [JsonPropertyName("wave_direction")] public double? WaveDirection { get; set; }
    [JsonPropertyName("wave_period")] public double? WavePeriod { get; set; }
    [JsonPropertyName("sea_surface_temperature")] public double? WaterTemp { get; set; }
}
