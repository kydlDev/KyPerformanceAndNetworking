// OccupiedZones.cs - Remembers which zones still hold objects, so the scene is walked once and not per zone (STR-05).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Remembers which zones still hold objects (STR-05). "Still in use" may be up to a second old, which only keeps a
///     zone a moment longer. "Empty" is only ever answered from this very frame, because the zone is taken away then.
/// </summary>
/// <typeparam name="TZone">The game's type for the place of a zone.</typeparam>
internal sealed class OccupiedZones<TZone>
{
    internal const double KeepSeconds = 1d;
    private const int Never = -1;
    private readonly HashSet<TZone> _zones = new();
    private int _frame = Never;
    private double _madeAt = double.NegativeInfinity;

    /// <summary>Must the scene be walked again before this zone can be answered?</summary>
    internal bool NeedsWalk(TZone zone, int frame, double now)
    {
        bool known = frame == _frame || (now - _madeAt < KeepSeconds && now >= _madeAt && _zones.Contains(zone));
        if (RuleLog.Due("OccupiedZones.NeedsWalk", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OccupiedZones.NeedsWalk", RuleLog.DetailSeconds,
                $"OccupiedZones.NeedsWalk: zone={zone}, {_zones.Count} zone(s) in use -> {!known}");
        }

        return !known;
    }

    /// <summary>A new walk starts. Expected outcome: nothing is remembered from before.</summary>
    internal void Begin(int frame, double now)
    {
        _zones.Clear();
        _frame = frame;
        _madeAt = now;
        if (RuleLog.Due("OccupiedZones.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OccupiedZones.Begin", RuleLog.DetailSeconds, $"OccupiedZones.Begin: frame={frame}");
        }
    }

    internal void Add(TZone zone)
    {
        _zones.Add(zone);

        if (RuleLog.Due("OccupiedZones.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OccupiedZones.Add", RuleLog.DetailSeconds, $"OccupiedZones.Add: {zone}, now {_zones.Count}");
        }
    }

    internal bool Holds(TZone zone)
    {
        return RuleLog.Decision("OccupiedZones.Holds", _zones.Contains(zone));
    }

    internal void Clear()
    {
        RuleLog.Verbose($"OccupiedZones.Clear: {_zones.Count} zone(s)");
        _zones.Clear();
        _frame = Never;
        _madeAt = double.NegativeInfinity;
    }
}
