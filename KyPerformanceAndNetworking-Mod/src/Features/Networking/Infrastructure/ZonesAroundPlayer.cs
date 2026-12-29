// ZonesAroundPlayer.cs - Which zones the game counts as near and as far around a place (NET-06).

using System;
using System.Collections.Generic;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Which zones the game counts as near and as far around a place (NET-06).</summary>
internal static class ZonesAroundPlayer
{
    private static bool IsFar(Vector2s zone, Vector2s other, int ring, SimulationDistance distance)
    {
        bool far = distance.IsClassic
            ? ring > distance.NearSimulationDistance
            : ZoneSystem.instance.ZonesWithinRadius(zone, other, distance.TotalSimulationDistance, true);
        return RuleLog.Decision("ZonesAroundPlayer.IsFar", far && ring <= distance.TotalSimulationDistance);
    }

    /// <summary>Expected outcome: every zone once, true = near, with the same borders as in the game.</summary>
    internal static Dictionary<uint, bool> Of(Vector2s zone, SimulationDistance distance)
    {
        var zones = new Dictionary<uint, bool> { [ZoneSystem.SectorToIndex(zone).Sector] = true };
        int near = distance.NearSimulationDistance;
        int far = distance.TotalSimulationDistance;
        for (int ring = 1; ring <= Math.Max(near, far); ring++)
        {
            foreach (Vector2s other in Ring(zone, ring))
            {
                bool isNear = ring <= near &&
                              (distance.IsClassic || ZoneSystem.instance.ZonesWithinRadius(zone, other, near));
                bool isFar = !isNear && IsFar(zone, other, ring, distance);
                uint index = ZoneSystem.SectorToIndex(other).Sector;
                if (isNear)
                {
                    zones[index] = true;
                }
                else if (isFar && !zones.ContainsKey(index))
                {
                    zones[index] = false;
                }
                else
                {
                    // it is known, or too far away
                }
            }
        }

        ModLog.Verbose($"ZonesAroundPlayer.Of: {zone.x}/{zone.y}, near={near}, far={far}, returns {zones.Count}");
        return zones;
    }

    // all zones that are exactly so many steps away, along one direction or the other
    private static IEnumerable<Vector2s> Ring(Vector2s zone, int ring)
    {
        for (int step = -ring; step <= ring; step++)
        {
            yield return new Vector2s(zone.x + step, zone.y - ring);
            yield return new Vector2s(zone.x + step, zone.y + ring);
            if (Math.Abs(step) < ring)
            {
                yield return new Vector2s(zone.x - ring, zone.y + step);
                yield return new Vector2s(zone.x + ring, zone.y + step);
            }
        }

        if (RuleLog.Due("ZonesAroundPlayer.Ring", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZonesAroundPlayer.Ring", RuleLog.DetailSeconds, $"ZonesAroundPlayer.Ring: ring {ring}");
        }
    }
}
