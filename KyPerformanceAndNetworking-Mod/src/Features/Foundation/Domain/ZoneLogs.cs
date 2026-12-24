// ZoneLogs.cs - The change logs of all zones that somebody watches (FND-01).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     The change logs of all zones that somebody watches (FND-01). A zone nobody watches costs nothing: whoever begins
///     to watch it looks at all of it once anyway.
/// </summary>
/// <typeparam name="T">The game's object for one record.</typeparam>
internal sealed class ZoneLogs<T>
{
    private readonly Dictionary<uint, ZoneLog<T>> _zones = new();

    internal int Watched => _zones.Count;

    /// <summary>Somebody reads this zone from now on. Expected outcome: its log.</summary>
    internal ZoneLog<T> Watch(uint zone)
    {
        if (!_zones.TryGetValue(zone, out ZoneLog<T> log))
        {
            log = new ZoneLog<T>();
            _zones[zone] = log;
        }

        log.Readers++;
        if (RuleLog.Due("ZoneLogs.Watch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneLogs.Watch", RuleLog.DetailSeconds,
                $"ZoneLogs.Watch: zone {zone}, readers={log.Readers}, zones={Watched}");
        }

        return log;
    }

    /// <summary>Somebody does not read this zone any more; the last one takes its log along.</summary>
    internal void Unwatch(uint zone)
    {
        if (_zones.TryGetValue(zone, out ZoneLog<T> log))
        {
            log.Readers--;
            if (log.Readers <= 0)
            {
                _zones.Remove(zone);
            }
        }

        if (RuleLog.Due("ZoneLogs.Unwatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneLogs.Unwatch", RuleLog.DetailSeconds, $"ZoneLogs.Unwatch: zone {zone}, zones={Watched}");
        }
    }

    /// <summary>A record of this zone changed. Expected outcome: true when somebody watches the zone.</summary>
    internal bool Note(uint zone, T record)
    {
        bool watched = _zones.TryGetValue(zone, out ZoneLog<T> log);
        if (watched)
        {
            log.Note(record);
        }

        if (RuleLog.Due("ZoneLogs.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneLogs.Note", RuleLog.DetailSeconds, $"ZoneLogs.Note: zone {zone}, watched={watched}");
        }

        return watched;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"ZoneLogs.Clear: {Watched} zone(s)");
        _zones.Clear();
    }
}
