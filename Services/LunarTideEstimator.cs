using Mausam.Models;

namespace Mausam.Services;

public interface ITideEstimator
{
    IReadOnlyList<TideEvent> Estimate(double lat, double lon, DateTimeOffset now, TimeSpan offset);
}

/// <summary>
/// Approximate semi-diurnal tides from lunar day length. Coastal users should treat this as guidance, not a navigation chart.
/// </summary>
public sealed class LunarTideEstimator : ITideEstimator
{
    public IReadOnlyList<TideEvent> Estimate(double lat, double lon, DateTimeOffset now, TimeSpan offset)
    {
        var localDate = now.ToOffset(offset).Date;
        var phaseHours = MoonPhaseHours(localDate);
        var lagHours = Math.Abs(lon) / 15.0 * 0.15 + Math.Abs(lat) / 90.0;
        var firstHigh = localDate.AddHours((phaseHours + lagHours) % 12.4);
        var events = new List<TideEvent>();
        var t = firstHigh;
        for (var i = 0; i < 4; i++)
        {
            var kind = i % 2 == 0 ? "High tide" : "Low tide";
            var height = i % 2 == 0 ? 1.6 + Math.Abs(Math.Sin(lat / 20.0)) * 0.6 : 0.35;
            events.Add(new TideEvent(new DateTimeOffset(t, offset), kind, Math.Round(height, 2)));
            t = t.AddHours(6.2);
        }
        return events.OrderBy(e => e.Time).ToList();
    }

    private static double MoonPhaseHours(DateTime date)
    {
        var synodic = 29.53058867;
        var known = new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc);
        var days = (date.ToUniversalTime() - known).TotalDays;
        var cycle = ((days % synodic) + synodic) % synodic;
        return cycle / synodic * 12.4;
    }
}
