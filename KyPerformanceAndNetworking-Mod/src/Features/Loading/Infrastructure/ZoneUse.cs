// ZoneUse.cs - Does a zone still hold objects? Only the zone and its neighbours are asked (STR-05).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Does a zone still hold objects? Only the zone and its neighbours are asked (STR-05). The game walks all objects
///     for every zone that was left behind, ten times a second; with 115,000 objects one walk takes 70 ms. The records
///     are already kept by zone. Something that moves may be drawn a little behind its record, so what stands close to
///     the border in a neighbour zone is looked at too.
/// </summary>
internal static class ZoneUse
{
    // half a zone, and how far a moving thing may be from its record
    private const float Reach = 32f + 16f;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZoneSystem.SectorIndex, List<ZDO>>> Portals =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZoneSystem.SectorIndex, List<ZDO>>>("m_portalObjects");

    private static readonly OccupiedZones<Vector2s> Zones = new();

    internal static bool HasObjects(ZNetScene scene, Vector2s zone)
    {
        double now = Time.unscaledTimeAsDouble;
        bool known = Zones.IsInUse(zone, now);
        bool used = known || Search(scene, zone);
        if (!known)
        {
            Zones.Saw(zone, used, now);
        }

        LoadingFeature.Lookup.Counter.Count(!known);
        if (RuleLog.Due("ZoneUse.HasObjects", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneUse.HasObjects", RuleLog.DetailSeconds,
                $"ZoneUse.HasObjects: zone {zone.x}/{zone.y}, known={known} -> {used}");
        }

        return used;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ZoneUse.Forget: keeps an answer {OccupiedZones<Vector2s>.KeepSeconds:0.0}s");
        Zones.Clear();
    }

    // the zone itself first: a zone in use is found with its first object
    private static bool Search(ZNetScene scene, Vector2s zone)
    {
        bool found = HoldsOne(scene, zone, zone);
        for (int east = -1; east <= 1 && !found; east++)
        {
            for (int north = -1; north <= 1 && !found; north++)
            {
                found = (east != 0 || north != 0) &&
                        HoldsOne(scene, zone, new Vector2s(zone.x + east, zone.y + north));
            }
        }

        return RuleLog.Decision("ZoneUse.Search", found);
    }

    private static bool HoldsOne(ZNetScene scene, Vector2s zone, Vector2s home)
    {
        ZoneSystem.SectorIndex index = ZoneSystem.SectorToIndex(home);
        bool found = StandsIn(scene, Sectors(ZDOMan.instance)[index.Sector], zone) ||
                     (Portals(ZDOMan.instance).TryGetValue(index, out List<ZDO> portals) &&
                      StandsIn(scene, portals, zone));
        return RuleLog.Decision("ZoneUse.HoldsOne", found);
    }

    private static bool StandsIn(ZNetScene scene, List<ZDO> records, Vector2s zone)
    {
        Vector3 middle = ZoneSystem.GetZonePos(zone);
        bool found = false;
        int count = records?.Count ?? 0;
        for (int i = 0; i < count && !found; i++)
        {
            if (records[i].Created && IsClose(records[i].GetPosition(), middle))
            {
                ZNetView view = scene.FindInstance(records[i]);
                found = view != null && !view.m_distant && ZoneSystem.GetZone(view.transform.position) == zone;
            }
        }

        if (RuleLog.Due("ZoneUse.StandsIn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneUse.StandsIn", RuleLog.DetailSeconds, $"ZoneUse.StandsIn: {count} record(s), returns " +
                                                                     $"{found}");
        }

        return found;
    }

    private static bool IsClose(Vector3 place, Vector3 middle)
    {
        return RuleLog.Decision("ZoneUse.IsClose",
            Math.Abs(place.x - middle.x) <= Reach && Math.Abs(place.z - middle.z) <= Reach);
    }
}
