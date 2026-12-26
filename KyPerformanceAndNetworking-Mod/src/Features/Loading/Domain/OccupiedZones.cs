// OccupiedZones.cs - Remembers for a moment which zones still hold objects (STR-05).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Remembers for a moment which zones still hold objects (STR-05). "Still in use" may be up to a second old, which
///     only keeps a zone a moment longer. "Empty" is never remembered, because the zone is taken away then.
/// </summary>
/// <typeparam name="TZone">The game's type for the place of a zone.</typeparam>
internal sealed class OccupiedZones<TZone>
{
    internal const double KeepSeconds = 1d;
    private readonly Dictionary<TZone, double> _seen = new();

    /// <summary>Expected outcome: false when nobody looked lately, or the zone was empty.</summary>
    internal bool IsInUse(TZone zone, double now)
    {
        return RuleLog.Decision("OccupiedZones.IsInUse",
            _seen.TryGetValue(zone, out double at) && now >= at && now - at < KeepSeconds);
    }

    /// <summary>What a look at the zone found just now.</summary>
    internal void Saw(TZone zone, bool used, double now)
    {
        if (used)
        {
            _seen[zone] = now;
        }
        else
        {
            _seen.Remove(zone);
        }

        if (RuleLog.Due("OccupiedZones.Saw", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OccupiedZones.Saw", RuleLog.DetailSeconds, $"OccupiedZones.Saw: {zone}, used={used}, " +
                                                                      $"{_seen.Count} known");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"OccupiedZones.Clear: {_seen.Count} zone(s)");
        _seen.Clear();
    }
}
