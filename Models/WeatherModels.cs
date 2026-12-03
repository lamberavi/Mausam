namespace Mausam.Models;

public record GeoPlace(
    string Name,
    string DisplayName,
    double Latitude,
    double Longitude,
    string? Country,
    string? Admin1,
    int Population);

public record CurrentWeather(
    DateTimeOffset ObservedAt,
    double TemperatureC,
    double FeelsLikeC,
    int Humidity,
    double PrecipitationMm,
    int WeatherCode,
    string Condition,
    string Icon,
    int CloudCover,
    double PressureHpa,
    double WindKmh,
    int WindDirection,
    double GustKmh,
    double UvIndex,
    double VisibilityKm,
    bool IsDay);

public record HourPoint(
    DateTimeOffset Time,
    double TemperatureC,
    int Humidity,
    int PrecipChance,
    double PrecipMm,
    double WindKmh,
    double UvIndex,
    double VisibilityKm,
    double? SoilMoisture,
    double? SoilTempC,
    int WeatherCode,
    double FeelsLikeC = 0,
    int WindDirection = 0,
    int CloudCover = 0);

public record DayForecast(
    DateOnly Date,
    int WeatherCode,
    string Condition,
    string Icon,
    double MaxC,
    double MinC,
    DateTimeOffset Sunrise,
    DateTimeOffset Sunset,
    double UvMax,
    double PrecipMm,
    int PrecipChance,
    double WindMaxKmh,
    int ComfortScore = 0);

public record AirQualityNow(
    int UsAqi,
    string UsAqiLabel,
    string UsAqiAdvice,
    int EuropeanAqi,
    double Pm25,
    double Pm10,
    double Ozone,
    double No2,
    double? AlderPollen,
    double? BirchPollen,
    double? GrassPollen,
    double? MugwortPollen,
    double? OlivePollen,
    double? RagweedPollen,
    double CombinedPollen,
    string PollenLabel);

public record MarineNow(
    bool Available,
    double? WaveHeightM,
    double? WavePeriodS,
    double? WaveDirectionDeg,
    double? WaterTempC,
    string SurfLabel,
    string BeachSafety);

public record TideEvent(DateTimeOffset Time, string Kind, double HeightM);

public record HealthInsight(
    string AqiHeadline,
    string HumidityNote,
    string UvNote,
    string AllergyNote,
    IReadOnlyList<string> Tips);

public record HourHighlight(string Id, string Label, string Value, string Time, string Hint);

public record HourlyOutlook(
    string Summary,
    double PeakC,
    double LowC,
    int MaxRainChance,
    string WettestLabel,
    string DriestStretch,
    string PeakAt = "—",
    string LowAt = "—",
    double RainTotalMm = 0,
    string NowStory = "—",
    string NextSix = "—",
    string Tonight = "—",
    string ClothingNow = "—",
    IReadOnlyList<HourHighlight>? Highlights = null)
{
    public IReadOnlyList<HourHighlight> Marks => Highlights ?? [];
}

public record FitnessHour(
    DateTimeOffset Time,
    string Label,
    string Detail,
    int Score,
    bool IsBest,
    double TemperatureC,
    int PrecipChance,
    double UvIndex,
    double WindKmh,
    int Humidity,
    int WeatherCode,
    string Icon,
    string Condition);

public record ActivityRating(string Name, string Icon, int Score, string Note);

public record FitnessInsight(
    string BestWindow,
    string HeatAlert,
    string WindNote,
    string ActivityPick,
    int CurrentRunScore,
    IReadOnlyList<ActivityRating> Activities,
    IReadOnlyList<FitnessHour> Hours);

public record TravelInsight(
    string PackingLine,
    IReadOnlyList<string> PackItems,
    IReadOnlyList<string> FlightAlerts);

public record FamilyInsight(
    string CommuteVerdict,
    string SchoolNote,
    string PickupNote,
    IReadOnlyList<string> Alerts);

public record GardenInsight(
    string MoistureLabel,
    string FrostAlert,
    string PlantingGuide,
    double? SoilMoisture,
    double? SoilTempC,
    IReadOnlyList<string> Tips);

public record CommuteInsight(
    string VisibilityLabel,
    string TrafficWeatherRisk,
    string FogStormNote,
    IReadOnlyList<string> Tips);

public record EventInsight(
    string ComfortIndex,
    int ComfortScore,
    string BestDay,
    string VenueAdvice,
    string WeekendNote,
    IReadOnlyList<DayForecast> Extended);

public record AlertItem(string Severity, string Title, string Detail);

public class DashboardViewModel
{
    public GeoPlace Place { get; set; } = default!;
    public string Timezone { get; set; } = "UTC";
    public CurrentWeather Current { get; set; } = default!;
    public AirQualityNow Air { get; set; } = default!;
    public MarineNow Marine { get; set; } = default!;
    public IReadOnlyList<HourPoint> Hours { get; set; } = [];
    public IReadOnlyList<HourPoint> NextHours { get; set; } = [];
    public HourlyOutlook HourlyOutlook { get; set; } = new("—", 0, 0, 0, "—", "—");
    public IReadOnlyList<DayForecast> Days { get; set; } = [];
    public string WindCardinal { get; set; } = "";
    public IReadOnlyList<TideEvent> Tides { get; set; } = [];
    public HealthInsight Health { get; set; } = default!;
    public FitnessInsight Fitness { get; set; } = default!;
    public TravelInsight Travel { get; set; } = default!;
    public FamilyInsight Family { get; set; } = default!;
    public GardenInsight Garden { get; set; } = default!;
    public CommuteInsight Commute { get; set; } = default!;
    public EventInsight Events { get; set; } = default!;
    public IReadOnlyList<AlertItem> Alerts { get; set; } = [];
    public IReadOnlyList<GeoPlace> SavedPlaces { get; set; } = [];
    public bool IsSaved { get; set; }
    public List<Mausam.Services.Place> OutingPlaces { get; set; } = new();
}

public class HomeViewModel
{
    public IReadOnlyList<GeoPlace> Featured { get; set; } = [];
    public IReadOnlyList<GeoPlace> SavedPlaces { get; set; } = [];
    public string? Query { get; set; }
    public IReadOnlyList<GeoPlace> SearchResults { get; set; } = [];
}

public class CompareViewModel
{
    public DashboardViewModel Left { get; set; } = default!;
    public DashboardViewModel Right { get; set; } = default!;
    public IReadOnlyList<GeoPlace> Choices { get; set; } = [];
}
