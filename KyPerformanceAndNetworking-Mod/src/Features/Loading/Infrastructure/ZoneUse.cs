// ZoneUse.cs - Does a zone still hold objects? One walk over the scene answers it for all zones (STR-05).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Does a zone still hold objects? One walk over the scene answers it for all zones (STR-05). The game walks all
///     objects again for every zone that was left behind, ten times a second.
/// </summary>
internal static class ZoneUse
{
    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> Instances =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private static readonly OccupiedZones<Vector2s> Zones = new();

    internal static bool HasObjects(ZNetScene scene, Vector2s zone)
    {
        bool walk = Zones.NeedsWalk(zone, Time.frameCount, Time.unscaledTimeAsDouble);
        if (walk)
        {
            Walk(Instances(scene));
        }

        LoadingFeature.Lookup.Counter.Count(walk);
        bool used = Zones.Holds(zone);
        if (RuleLog.Due("ZoneUse.HasObjects", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneUse.HasObjects", RuleLog.DetailSeconds,
                $"ZoneUse.HasObjects: zone {zone.x}/{zone.y}, walked={walk} -> {used}");
        }

        return used;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ZoneUse.Forget: keeps an answer {OccupiedZones<Vector2s>.KeepSeconds:0.0}s");
        Zones.Clear();
    }

    private static void Walk(Dictionary<ZDO, ZNetView> instances)
    {
        Zones.Begin(Time.frameCount, Time.unscaledTimeAsDouble);
        foreach (ZNetView view in instances.Values)
        {
            if (view && !view.m_distant)
            {
                Zones.Add(ZoneSystem.GetZone(view.transform.position));
            }
        }

        if (RuleLog.Due("ZoneUse.Walk", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneUse.Walk", RuleLog.DetailSeconds, $"ZoneUse.Walk: {instances.Count} object(s)");
        }
    }
}
