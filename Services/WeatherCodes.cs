namespace Mausam.Services;

public static class WeatherCodes
{
    public static (string Label, string Icon) Describe(int code, bool isDay = true)
    {
        return code switch
        {
            0 => ("Clear sky", isDay ? "☀️" : "🌙"),
            1 => ("Mainly clear", isDay ? "🌤️" : "🌙"),
            2 => ("Partly cloudy", "⛅"),
            3 => ("Overcast", "☁️"),
            45 or 48 => ("Fog", "🌫️"),
            51 or 53 or 55 => ("Drizzle", "🌦️"),
            56 or 57 => ("Freezing drizzle", "🌧️"),
            61 or 63 or 65 => ("Rain", "🌧️"),
            66 or 67 => ("Freezing rain", "🌧️"),
            71 or 73 or 75 or 77 => ("Snow", "❄️"),
            80 or 81 or 82 => ("Rain showers", "🌦️"),
            85 or 86 => ("Snow showers", "🌨️"),
            95 => ("Thunderstorm", "⛈️"),
            96 or 99 => ("Thunderstorm with hail", "⛈️"),
            _ => ("Mixed conditions", "🌡️")
        };
    }

    public static bool IsSevere(int code) =>
        code is 66 or 67 or 75 or 82 or 86 or 95 or 96 or 99;

    public static bool IsFog(int code) => code is 45 or 48;

    public static bool IsRain(int code) =>
        code is >= 51 and <= 67 or >= 80 and <= 82;

    public static string Cardinal(int degrees)
    {
        var dirs = new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        var i = (int)Math.Round(degrees / 45.0) % 8;
        if (i < 0) i += 8;
        return dirs[i];
    }
}
