// ZonesAround.cs - Makes the zones around the player, the nearest first (STR-07).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Makes the zones around the player, the nearest first (STR-07). The game goes row by row over the map and makes
///     one zone each tenth of a second; behind a loading screen this makes as many as fit into the time. What a zone
///     holds, and when it may be made, stays the game's decision.
/// </summary>
internal static class ZonesAround
{
    private static readonly AccessTools.FieldRef<ZoneSystem, SimulationDistance> Distance =
        AccessTools.FieldRefAccess<ZoneSystem, SimulationDistance>("m_simulationDistance");

    private static readonly Func<ZoneSystem, Vector2s, bool> Poke =
        AccessTools.MethodDelegate<Func<ZoneSystem, Vector2s, bool>>(AccessTools.Method(typeof(ZoneSystem),
            "PokeLocalZone"));

    private static readonly Stopwatch Clock = new();

    /// <summary>Expected outcome: true when a zone was made, which the game takes as "busy".</summary>
    internal static bool Make(ZoneSystem zones, Vector3 place)
    {
        Vector2s home = ZoneSystem.GetZone(place);
        SimulationDistance reach = Distance(zones);
        int radius = reach.NearSimulationDistance;
        bool loading = SpareTime.Loading;
        IReadOnlyList<KeyValuePair<int, int>> steps = ZoneOrder.Around(radius);
        Clock.Restart();
        int made = 0;
        for (int i = 0; i < steps.Count && WorkLimit.MayMakeZone(made, Clock.Elapsed.TotalMilliseconds, loading); i++)
        {
            var zone = new Vector2s(home.x + steps[i].Key, home.y + steps[i].Value);
            bool wanted = i == 0 || reach.IsClassic || zones.ZonesWithinRadius(home, zone, radius);
            made += wanted && Poke(zones, zone) ? 1 : 0;
        }

        if (made > 0)
        {
            LoadingFeature.Zones.Counter.Count(true);
        }

        if (RuleLog.Due("ZonesAround.Make", RuleLog.StatusSeconds))
        {
            RuleLog.Every("ZonesAround.Make", RuleLog.StatusSeconds,
                $"ZonesAround.Make: made={made}, loading={loading}, took={Clock.Elapsed.TotalMilliseconds:0.0}ms");
        }

        return made > 0;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ZonesAround.Forget: last run took {Clock.Elapsed.TotalMilliseconds:0.0}ms");
        Clock.Reset();
    }
}
