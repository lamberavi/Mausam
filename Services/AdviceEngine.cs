using Mausam.Models;

namespace Mausam.Services;

public interface IAdviceEngine
{
    void Apply(DashboardViewModel model);
}

public sealed class AdviceEngine : IAdviceEngine
{
    public void Apply(DashboardViewModel model)
    {
        var now = model.Current.ObservedAt;
        var nextHours = model.Hours.Where(h => h.Time >= now.AddHours(-1)).Take(24).ToList();
        var today = model.Days.FirstOrDefault();

        model.NextHours = nextHours;
        model.HourlyOutlook = BuildHourlyOutlook(nextHours);
        model.WindCardinal = WeatherCodes.Cardinal(model.Current.WindDirection);
        model.Health = BuildHealth(model);
        model.Fitness = BuildFitness(model, nextHours, today);
        model.Travel = BuildTravel(model, today);
        model.Family = BuildFamily(model, today, nextHours);
        model.Garden = BuildGarden(model, nextHours);
        model.Commute = BuildCommute(model, nextHours);
        model.Events = BuildEvents(model);
        model.Alerts = BuildAlerts(model);
    }

    private static HealthInsight BuildHealth(DashboardViewModel m)
    {
        var humidity = m.Current.Humidity switch
        {
            < 30 => "Dry air may irritate skin and airways. Moisturize and hydrate.",
            > 70 => "Sticky humidity can worsen asthma and heat stress. Pace outdoor time.",
            _ => "Humidity is in a comfortable band for most people."
        };
        var uv = m.Current.UvIndex switch
        {
            < 3 => "UV is low — sunglasses optional.",
            < 6 => "Moderate UV — sunscreen if you will be out more than 20 minutes.",
            < 8 => "High UV — SPF 30+, hat, and shade at midday.",
            _ => "Very high UV — limit sun between 10:00 and 16:00."
        };
        var allergy = m.Air.CombinedPollen switch
        {
            >= 50 => $"Pollen is {m.Air.PollenLabel.ToLowerInvariant()}. Keep windows closed and rinse after being outside.",
            > 0 => $"Pollen is {m.Air.PollenLabel.ToLowerInvariant()}. Sensitive users should carry antihistamines if prescribed.",
            _ => "Pollen sensors have little data for this region. Watch local allergy reports if you are sensitive."
        };
        var tips = new List<string> { m.Air.UsAqiAdvice };
        if (m.Current.Humidity > 65 && m.Air.UsAqi > 100)
            tips.Add("Poor air plus humidity: prefer indoor workouts today.");
        return new HealthInsight($"US AQI {m.Air.UsAqi} · {m.Air.UsAqiLabel}", humidity, uv, allergy, tips);
    }

    private static HourlyOutlook BuildHourlyOutlook(List<HourPoint> hours)
    {
        if (hours.Count == 0)
            return new HourlyOutlook("Hourly data is still filling in.", 0, 0, 0, "—", "—");

        var peak = hours.MaxBy(h => h.TemperatureC)!;
        var low = hours.MinBy(h => h.TemperatureC)!;
        var wet = hours.MaxBy(h => h.PrecipChance)!;
        var uvPeak = hours.MaxBy(h => h.UvIndex)!;
        var windy = hours.MaxBy(h => h.WindKmh)!;
        var outdoor = hours
            .Select(h => (Hour: h, Score: OutdoorScore(h)))
            .OrderByDescending(x => x.Score)
            .First().Hour;
        var rainHours = hours.Count(h => h.PrecipChance >= 40);
        var rainMm = hours.Sum(h => h.PrecipMm);
        var dryRun = 0;
        var bestDry = 0;
        string driest = "Short dry gaps only";
        HourPoint? dryStart = null;
        HourPoint? bestStart = null;
        HourPoint? bestEnd = null;
        foreach (var h in hours)
        {
            if (h.PrecipChance < 30)
            {
                dryStart ??= h;
                dryRun++;
                if (dryRun > bestDry)
                {
                    bestDry = dryRun;
                    bestStart = dryStart;
                    bestEnd = h;
                }
            }
            else
            {
                dryRun = 0;
                dryStart = null;
            }
        }
        if (bestDry >= hours.Count - 1)
            driest = "Dry all day";
        else if (bestStart is not null && bestEnd is not null && bestDry >= 3)
            driest = $"Dry {bestStart.Time:HH:mm}–{bestEnd.Time.AddHours(1):HH:mm}";

        var summary = rainHours >= 8
            ? $"Unsettled stretch — rain stays in the picture, peaking around {wet.Time:HH:mm} ({wet.PrecipChance}%)."
            : rainHours >= 2
                ? $"Mostly usable, with showers possible near {wet.Time:HH:mm} ({wet.PrecipChance}%). Peak {peak.TemperatureC:0}° at {peak.Time:HH:mm}."
                : peak.TemperatureC >= 32
                    ? $"Dry and hot. Peak {peak.TemperatureC:0}° around {peak.Time:HH:mm} — plan shade after midday."
                    : $"A settled 24 hours. Peak {peak.TemperatureC:0}° / low {low.TemperatureC:0}°.";

        var now = hours[0];
        var nextSix = hours.Take(6).ToList();
        var rain6 = nextSix.Max(h => h.PrecipChance);
        var nextSixText = rain6 >= 50
            ? $"Showers likely in the next six hours — peak {rain6}% around {nextSix.MaxBy(h => h.PrecipChance)!.Time:HH:mm}."
            : rain6 >= 30
                ? $"A few clouds and a {rain6}% rain chance before {nextSix.Last().Time:HH:mm}."
                : $"The next six hours stay mostly dry. Air around {nextSix.Average(h => h.TemperatureC):0}°.";
        var night = hours.Where(h => h.Time.Hour is >= 20 or < 5).ToList();
        var tonight = night.Count == 0
            ? "Night hours still loading."
            : night.Max(h => h.PrecipChance) >= 45
                ? $"Overnight looks wet ({night.Max(h => h.PrecipChance)}% rain, low near {night.Min(h => h.TemperatureC):0}°)."
                : $"A quiet night — low near {night.Min(h => h.TemperatureC):0}°, rain stays under {night.Max(h => h.PrecipChance)}%.";
        var nowStory = $"{now.TemperatureC:0}° now, feels {now.FeelsLikeC:0}°. {Wear(now)}";

        var marks = new List<HourHighlight>
        {
            new("peak", "Hottest", $"{peak.TemperatureC:0}°", peak.Time.ToString("HH:mm"), "Peak heat — shade and water if you stay out."),
            new("low", "Coolest", $"{low.TemperatureC:0}°", low.Time.ToString("HH:mm"), "Coolest hour in this window."),
            new("rain", "Rain peak", wet.PrecipChance < 15 ? "Dry" : $"{wet.PrecipChance}%", wet.Time.ToString("HH:mm"), wet.PrecipMm > 0 ? $"{wet.PrecipMm:0.0} mm possible this hour." : "Highest rain chance."),
            new("uv", "UV peak", uvPeak.UvIndex.ToString("0.0"), uvPeak.Time.ToString("HH:mm"), uvPeak.UvIndex >= 6 ? "SPF and a hat if you are outdoors." : "UV stays gentle."),
            new("wind", "Windiest", $"{windy.WindKmh:0} km/h", windy.Time.ToString("HH:mm"), $"From the {WeatherCodes.Cardinal(windy.WindDirection)}."),
            new("out", "Best outdoor", $"{outdoor.TemperatureC:0}°", outdoor.Time.ToString("HH:mm"), Outing(outdoor))
        };

        return new HourlyOutlook(
            summary, peak.TemperatureC, low.TemperatureC, wet.PrecipChance, wet.Time.ToString("HH:mm"), driest,
            peak.Time.ToString("HH:mm"), low.Time.ToString("HH:mm"), Math.Round(rainMm, 1),
            nowStory, nextSixText, tonight, Wear(now), marks);
    }

    private static int OutdoorScore(HourPoint h)
    {
        var score = 80;
        score -= Math.Clamp(h.PrecipChance / 2, 0, 40);
        if (h.TemperatureC is < 12 or > 33) score -= 14;
        if (h.WindKmh > 32) score -= 10;
        if (h.UvIndex > 8) score -= 8;
        if (h.Time.Hour is < 7 or > 20) score -= 12;
        return score;
    }

    private static string Wear(HourPoint h)
    {
        var baseLayer = h.FeelsLikeC switch
        {
            >= 32 => "Light cotton, hat, and water.",
            >= 26 => "Breathable clothes and sunglasses.",
            >= 18 => "A light layer is optional.",
            >= 10 => "Sweater or light jacket.",
            _ => "Coat, closed shoes, warm layer."
        };
        if (h.PrecipChance >= 40) baseLayer += " Pack a compact umbrella.";
        else if (h.WindKmh >= 30) baseLayer += " Add a windbreaker.";
        else if (h.UvIndex >= 6) baseLayer += " SPF if you will be out.";
        return baseLayer;
    }

    private static string Outing(HourPoint h)
    {
        if (h.PrecipChance >= 60) return "Stay near cover — rain is likely.";
        if (h.FeelsLikeC >= 34) return "Short outdoor bursts only; seek shade.";
        if (h.UvIndex >= 8) return "Good for a walk if you have shade and SPF.";
        if (h.PrecipChance < 25 && h.TemperatureC is >= 14 and <= 30) return "Excellent for errands, dining, or a long walk.";
        return "Usable outdoors with a simple weather plan.";
    }

    private static FitnessInsight BuildFitness(DashboardViewModel m, List<HourPoint> hours, DayForecast? today)
    {
        var scored = hours
            .Where(h => h.Time.Hour is >= 5 and <= 20)
            .Select(h => (Hour: h, Score: ScoreRun(h, m.Air.UsAqi)))
            .OrderByDescending(x => x.Score)
            .ToList();

        var bestTimes = scored.Take(3).Select(x => x.Hour.Time).ToHashSet();
        var window = scored.Count == 0
            ? "Check later today"
            : string.Join(" · ", scored.Take(3).Select(b => b.Hour.Time.ToString("HH:mm")));

        var heat = m.Current.FeelsLikeC switch
        {
            >= 41 => "Extreme heat alert — skip intense outdoor training.",
            >= 32 => "Heat warning — run early, take water, shorten the session.",
            <= 5 => "Cold conditions — warm up longer and watch icy paths.",
            _ => "Temperature is workable for most outdoor training."
        };

        var from = WeatherCodes.Cardinal(m.Current.WindDirection);
        var wind = m.Current.WindKmh switch
        {
            >= 40 => $"Strong wind from the {from} ({m.Current.WindKmh:0} km/h, gusts {m.Current.GustKmh:0}). Avoid exposed ridgelines.",
            >= 25 => $"Breezy from the {from} ({m.Current.WindKmh:0} km/h). Headwind will slow pace.",
            _ => $"Wind is mild at {m.Current.WindKmh:0} km/h from the {from}."
        };

        var nowHour = hours.FirstOrDefault() ?? new HourPoint(m.Current.ObservedAt, m.Current.TemperatureC, m.Current.Humidity, 0, 0, m.Current.WindKmh, m.Current.UvIndex, m.Current.VisibilityKm, null, null, m.Current.WeatherCode);
        var runNow = ScoreRun(nowHour, m.Air.UsAqi);
        var cycleNow = Math.Clamp(runNow - (m.Current.WindKmh > 28 ? 12 : 0), 5, 99);
        var swimNow = m.Marine.Available
            ? Math.Clamp(70 + (m.Current.TemperatureC is >= 24 and <= 33 ? 15 : -10) - (m.Marine.WaveHeightM is > 2 ? 25 : 0), 5, 99)
            : Math.Clamp(55 - (m.Current.FeelsLikeC >= 32 ? 0 : 15), 5, 99);
        var indoorNow = Math.Clamp(40 + (m.Current.FeelsLikeC >= 32 ? 35 : 0) + (nowHour.PrecipChance >= 50 ? 25 : 0) + (m.Air.UsAqi >= 120 ? 20 : 0), 20, 99);

        var pick = new[]
        {
            (Name: "Easy outdoor run", Score: runNow),
            (Name: "Cycling", Score: cycleNow),
            (Name: "Swim / water work", Score: swimNow),
            (Name: "Indoor strength or yoga", Score: indoorNow)
        }.OrderByDescending(x => x.Score).First();

        var activities = new List<ActivityRating>
        {
            new("Run", "🏃", runNow, runNow >= 70 ? "Go — conditions favour an easy-to-tempo run." : "Shorten or shift to a cooler hour."),
            new("Cycle", "🚴", cycleNow, m.Current.WindKmh >= 28 ? "Expect a stubborn headwind on exposed roads." : "Road and path conditions look usable."),
            new("Swim", "🏊", swimNow, m.Marine.Available ? m.Marine.SurfLabel : "No nearby marine feed — use a pool if heat builds."),
            new("Indoor", "🧘", indoorNow, indoorNow >= 75 ? "Heat, rain, or air quality makes indoor work the smarter call." : "Optional — outdoor still wins if you prefer it.")
        };

        var hourCards = hours.Take(12).Select(h =>
        {
            var (cond, icon) = WeatherCodes.Describe(h.WeatherCode, h.Time.Hour is >= 6 and <= 19);
            var score = ScoreRun(h, m.Air.UsAqi);
            var label = h.Time.ToString("HH:mm");
            var detail = $"{h.TemperatureC:0}° · rain {h.PrecipChance}% · UV {h.UvIndex:0.0}";
            return new FitnessHour(h.Time, label, detail, score, bestTimes.Contains(h.Time), h.TemperatureC, h.PrecipChance, h.UvIndex, h.WindKmh, h.Humidity, h.WeatherCode, icon, cond);
        }).ToList();

        var sunrise = today?.Sunrise.ToString("HH:mm") ?? "--";
        var sunset = today?.Sunset.ToString("HH:mm") ?? "--";
        return new FitnessInsight(
            $"Best running hours: {window} · Sunrise {sunrise} · Sunset {sunset}",
            heat,
            wind,
            $"Best session now: {pick.Name} (score {pick.Score}).",
            runNow,
            activities,
            hourCards);
    }

    private static int ScoreRun(HourPoint h, int aqi)
    {
        var score = 100;
        if (h.TemperatureC is < 8 or > 28) score -= 25;
        if (h.PrecipChance > 40) score -= 20;
        if (h.UvIndex > 7) score -= 15;
        if (h.WindKmh > 28) score -= 10;
        if (aqi > 100) score -= 20;
        if (h.Time.Hour is >= 6 and <= 9 or >= 17 and <= 19) score += 10;
        return score;
    }

    private static TravelInsight BuildTravel(DashboardViewModel m, DayForecast? today)
    {
        var items = new List<string> { "ID / tickets", "Phone charger" };
        var rain = today?.PrecipChance ?? 0;
        if (rain >= 40 || WeatherCodes.IsRain(m.Current.WeatherCode))
            items.Add("Raincoat / compact umbrella");
        if (m.Current.TemperatureC <= 12 || (today?.MinC ?? 20) <= 10)
            items.Add("Warm layer");
        if (m.Current.TemperatureC >= 28 || (today?.MaxC ?? 0) >= 32)
            items.Add("Breathable clothes, sunscreen, water bottle");
        if (m.Current.UvIndex >= 6)
            items.Add("Sunglasses and SPF");
        if (m.Air.UsAqi >= 150)
            items.Add("N95 / KN95 mask");

        var city = m.Place.Name;
        var packing = rain >= 50
            ? $"Carry a raincoat in {city}."
            : m.Current.TemperatureC >= 32
                ? $"Pack light, breathable clothes for {city} — it is hot."
                : m.Current.TemperatureC <= 8
                    ? $"Pack a warm jacket for {city}."
                    : $"Standard day bag for {city}; check rain chance ({rain}%).";

        var alerts = new List<string>();
        if (WeatherCodes.IsSevere(m.Current.WeatherCode) || (today?.WeatherCode is int c && WeatherCodes.IsSevere(c)))
            alerts.Add("Severe weather may delay flights and airport transfers.");
        if (WeatherCodes.IsFog(m.Current.WeatherCode) || m.Current.VisibilityKm < 2)
            alerts.Add("Low visibility — possible flight holds and slower taxis.");
        if (m.Current.WindKmh >= 50 || m.Current.GustKmh >= 70)
            alerts.Add("Strong winds can ground small aircraft and ferries.");
        if (alerts.Count == 0)
            alerts.Add("No severe travel weather flagged for the next few hours.");

        return new TravelInsight(packing, items, alerts);
    }

    private static FamilyInsight BuildFamily(DashboardViewModel m, DayForecast? today, List<HourPoint> hours)
    {
        var morning = hours.FirstOrDefault(h => h.Time.Hour is >= 7 and <= 9);
        var rainSoon = hours.Take(6).Any(h => h.PrecipChance >= 50 || h.PrecipMm >= 0.4);
        var commute = (morning, rainSoon, m.Current.VisibilityKm) switch
        {
            (_, true, _) => "Wet school run — waterproofs and extra travel time.",
            (_, _, < 2) => "Foggy commute — leave earlier and use lights.",
            var (h, _, _) when h is not null && h.TemperatureC <= 6 => "Cold morning — hats and warm layers for the kids.",
            _ => "School commute looks manageable."
        };
        var school = today is null
            ? "Check the 24-hour strip for pickup time rain."
            : $"Today: {today.Condition.ToLowerInvariant()}, high {today.MaxC:0}° / low {today.MinC:0}°, rain {today.PrecipChance}%.";
        var alerts = new List<string>();
        if (rainSoon) alerts.Add("Rain alert in the next 6 hours.");
        if (WeatherCodes.IsSevere(m.Current.WeatherCode))
            alerts.Add("Severe weather warning — keep children indoors if storms arrive.");
        if (m.Current.VisibilityKm < 2)
            alerts.Add("Low visibility on the school route.");
        if (alerts.Count == 0) alerts.Add("No family weather warnings right now.");
        var pickupRain = hours.Where(h => h.Time.Hour is >= 14 and <= 18)
            .Select(h => h.PrecipChance).DefaultIfEmpty(0).Max();
        var pickup = pickupRain >= 50
            ? $"School pickup looks wet — up to {pickupRain}% rain between 14:00 and 18:00."
            : pickupRain >= 30
                ? $"Keep a compact umbrella for pickup ({pickupRain}% rain this afternoon)."
                : "Afternoon pickup looks dry enough for outdoor play.";
        return new FamilyInsight(commute, school, pickup, alerts.Distinct().Take(5).ToList());
    }

    private static GardenInsight BuildGarden(DashboardViewModel m, List<HourPoint> hours)
    {
        var soilM = hours.Select(h => h.SoilMoisture).FirstOrDefault(v => v.HasValue);
        var soilT = hours.Select(h => h.SoilTempC).FirstOrDefault(v => v.HasValue);
        var rain48 = m.Days.Take(2).Sum(d => d.PrecipMm);
        var minTonight = m.Days.FirstOrDefault()?.MinC ?? m.Current.TemperatureC;
        var moisture = (soilM, rain48) switch
        {
            ( >= 0.28, _) => "Soil is wet — skip watering.",
            (_, >= 8) => "Rain is coming — hold off irrigation.",
            ( <= 0.12, _) => "Soil is drying — water in the evening.",
            _ => "Soil moisture is moderate."
        };
        var frost = minTonight <= 2
            ? $"Frost alert: overnight low near {minTonight:0}°C. Cover tender plants."
            : "No frost expected tonight.";
        var month = m.Current.ObservedAt.Month;
        var planting = month switch
        {
            12 or 1 or 2 => "Cool season: protect beds, plan pruning, start indoor seedlings.",
            3 or 4 or 5 => "Spring window: sow hardy greens if nights stay above frost.",
            6 or 7 or 8 => "Warm season: mulch to lock moisture, harvest early in the day.",
            _ => "Shoulder season: plant bulbs / brassicas and clear spent crops."
        };
        var tips = new List<string> { moisture, frost, planting, $"48-hour rainfall forecast: {rain48:0.0} mm." };
        return new GardenInsight(moisture, frost, planting, soilM, soilT, tips);
    }

    private static CommuteInsight BuildCommute(DashboardViewModel m, List<HourPoint> hours)
    {
        var vis = m.Current.VisibilityKm;
        var visLabel = vis switch
        {
            < 1 => "Very poor visibility",
            < 3 => "Reduced visibility",
            < 8 => "Hazy",
            _ => "Clear visibility"
        };
        var rain = hours.Take(3).Select(h => h.PrecipChance).DefaultIfEmpty(0).Max();
        var risk = (vis, rain, m.Current.WindKmh, WeatherCodes.IsFog(m.Current.WeatherCode)) switch
        {
            (_, _, _, true) => "High delay risk — fog on roads.",
            ( < 2, _, _, _) => "High delay risk — low visibility.",
            (_, >= 70, _, _) => "Moderate-high risk — heavy rain likely.",
            (_, _, >= 45, _) => "Moderate risk — strong crosswinds.",
            _ => "Typical traffic weather — no extra weather delay expected."
        };
        var fogStorm = WeatherCodes.IsSevere(m.Current.WeatherCode)
            ? "Storm alert: avoid flooded underpasses and pull over if lightning is close."
            : WeatherCodes.IsFog(m.Current.WeatherCode)
                ? "Fog alert: use dipped headlights, not high beams."
                : "No fog or storm warning for the next commute block.";
        var tips = new List<string> { visLabel + $" ({vis:0.0} km)", risk, fogStorm };
        return new CommuteInsight(visLabel, risk, fogStorm, tips);
    }

    private static EventInsight BuildEvents(DashboardViewModel m)
    {
        var scored = m.Days.Take(14).Select(d =>
        {
            var score = 80;
            score -= Math.Clamp(d.PrecipChance / 2, 0, 40);
            if (d.MaxC is < 12 or > 34) score -= 15;
            if (d.WindMaxKmh > 35) score -= 10;
            if (WeatherCodes.IsSevere(d.WeatherCode)) score -= 25;
            score = Math.Clamp(score, 5, 99);
            return (Day: d, Score: score);
        }).ToList();

        if (scored.Count == 0)
            return new EventInsight("No forecast", 0, "—", "Wait for a fresh forecast before locking a venue.", "No weekend data yet.", []);

        var withScores = scored.Select(x => x.Day with { ComfortScore = x.Score }).ToList();
        m.Days = withScores;
        var best = scored.OrderByDescending(x => x.Score).First();
        var todayScore = scored[0].Score;
        var label = todayScore switch
        {
            >= 80 => "Excellent comfort",
            >= 65 => "Comfortable",
            >= 50 => "Mixed — have a backup plan",
            _ => "Poor outdoor comfort"
        };
        var venue = best.Score >= 75 && best.Day.PrecipChance < 40
            ? $"Outdoor venue is a strong call on {best.Day.Date:dddd d MMM} (comfort {best.Score})."
            : best.Day.PrecipChance >= 55
                ? $"Keep a tent or indoor backup — rain {best.Day.PrecipChance}% on the best available day."
                : $"Comfort peaks on {best.Day.Date:dddd d MMM}. Have shade and a light weather plan.";
        var weekend = scored
            .Where(x => x.Day.Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();
        var weekendNote = weekend.Day is null
            ? "Weekend outlook still loading."
            : $"Best weekend slot: {weekend.Day.Date:dddd d MMM} · comfort {weekend.Score} · rain {weekend.Day.PrecipChance}%.";
        return new EventInsight(label, todayScore, $"{best.Day.Date:ddd d MMM} (comfort {best.Score})", venue, weekendNote, withScores);
    }

    private static List<AlertItem> BuildAlerts(DashboardViewModel m)
    {
        var list = new List<AlertItem>();
        if (WeatherCodes.IsSevere(m.Current.WeatherCode))
            list.Add(new AlertItem("danger", "Severe weather", m.Current.Condition + " is in effect."));
        if (m.Current.FeelsLikeC >= 41)
            list.Add(new AlertItem("danger", "Extreme heat", "Dangerous heat index for outdoor work and sport."));
        else if (m.Current.FeelsLikeC >= 32)
            list.Add(new AlertItem("warn", "Heat alert", "Slow down outdoor activity and drink water."));
        if (m.Days.FirstOrDefault()?.MinC <= 2)
            list.Add(new AlertItem("warn", "Frost risk", "Overnight temperatures may damage plants and ice untreated roads."));
        if (m.Air.UsAqi >= 150)
            list.Add(new AlertItem("warn", "Air quality", m.Air.UsAqiLabel + " — limit outdoor exertion."));
        if (m.Current.VisibilityKm < 2)
            list.Add(new AlertItem("warn", "Low visibility", "Fog or haze may slow flights and road travel."));
        if (list.Count == 0)
            list.Add(new AlertItem("ok", "All clear", "No severe alerts for this location right now."));
        return list;
    }
}