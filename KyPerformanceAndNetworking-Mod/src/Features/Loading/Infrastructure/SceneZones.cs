// SceneZones.cs - The zones around the player, and which of their records were looked at (STR-02).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>The zones around the player, and which of their records were looked at (STR-02).</summary>
internal static class SceneZones
{
    // about a quarter of a millisecond
    private const int LooksPerRun = 4000;

    // after one whole round only what nobody told about is missing: 1.6 ms of every frame were spent on that
    private const int LooksAfterwards = 1000;
    private const double RestSeconds = 2d;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZoneSystem.SectorIndex, List<ZDO>>> Portals =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZoneSystem.SectorIndex, List<ZDO>>>("m_portalObjects");

    private static Dictionary<uint, bool> _zones = new();
    private static List<uint> _order = new();
    private static (int East, int North, int Near, int Far) _place;
    private static int _looks = LooksPerRun;
    private static int _nextPlace;
    private static int _nextZone;
    private static double _restUntil;

    /// <summary>Was every zone looked at since the player came here?</summary>
    internal static bool AllSeen => _nextZone >= _order.Count;

    /// <summary>
    ///     The place of the player. Expected outcome: true when other zones are around him now. Zones that were not in
    ///     reach before come first: there is what must be created.
    /// </summary>
    internal static bool Enter(Vector3 player, bool again)
    {
        Vector2s zone = ZoneSystem.GetZone(player);
        SimulationDistance reach = ZNet.instance.GetSyncedSimulationDistance();
        (int, int, int, int) place = (zone.x, zone.y, reach.NearSimulationDistance, reach.TotalSimulationDistance);
        bool fresh = again || place != _place;
        if (fresh)
        {
            _place = place;
            Dictionary<uint, bool> before = _zones;
            _zones = ZonesAroundPlayer.Of(zone, reach);
            _order = _zones.Keys.OrderBy(one => before.ContainsKey(one) ? 1 : 0).ToList();
            _nextZone = 0;
            _nextPlace = 0;
            _looks = LooksPerRun;
            ModLog.Verbose($"SceneZones.Enter: {zone.x}/{zone.y}, {_order.Count} zone(s)");
        }

        return RuleLog.Decision("SceneZones.Enter", fresh);
    }

    /// <summary>Is the record in one of the zones around the player? Far away only what is seen from afar.</summary>
    internal static bool Reaches(ZDO record)
    {
        bool here = _zones.TryGetValue(record.GetSectorIndex().Sector, out bool near) && (near || record.Distant);
        return RuleLog.Decision("SceneZones.Reaches", here);
    }

    /// <summary>Is it in one of the near zones? Only for a record that is in reach.</summary>
    internal static bool IsNear(ZDO record)
    {
        return RuleLog.Decision("SceneZones.IsNear", _zones[record.GetSectorIndex().Sector]);
    }

    /// <summary>The inside of a dungeon nobody is near; another zone of the player looks at everything again.</summary>
    internal static bool IsQuiet(ZDO record)
    {
        Vector3 place = record.GetPosition();
        bool quiet = false;
        if (place.y > AwakeInsides.InsideFrom)
        {
            Vector2s zone = ZoneSystem.GetZone(place);
            quiet = !CreationOrder.IsNearInside(zone.x, zone.y, _place.East, _place.North);
        }

        return RuleLog.Decision("SceneZones.IsQuiet", quiet);
    }

    /// <summary>
    ///     Some records in each run: after a new place the next round begins at once, otherwise after a rest.
    /// </summary>
    internal static void Look(ZNetScene scene, Vector3 player)
    {
        if (_nextZone >= _order.Count && Time.unscaledTimeAsDouble >= _restUntil)
        {
            _nextZone = 0;
            _nextPlace = 0;
            _looks = LooksAfterwards;
        }

        // nobody sees a long frame behind a loading screen
        int left = SpareTime.Loading ? int.MaxValue : _looks;
        while (left > 0 && _nextZone < _order.Count)
        {
            left -= LookAtZone(scene, player, left);
        }

        if (RuleLog.Due("SceneZones.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneZones.Look", RuleLog.DetailSeconds, $"SceneZones.Look: at zone {_nextZone}, {left} " +
                                                                    $"left");
        }
    }

    internal static string Text()
    {
        return RuleLog.Decision("SceneZones.Text", $"zone {_nextZone} of {_order.Count}");
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SceneZones.Forget: {_order.Count} zone(s)");
        _zones.Clear();
        _order.Clear();
    }

    // at so many records of the next zone at most; returns how many looks it took
    private static int LookAtZone(ZNetScene scene, Vector3 player, int most)
    {
        var zone = new ZoneSystem.SectorIndex(_order[_nextZone]);
        List<ZDO> all = Sectors(ZDOMan.instance)[zone.Sector];
        if (_nextPlace == 0 && Portals(ZDOMan.instance).TryGetValue(zone, out List<ZDO> portals))
        {
            portals.ForEach(record => SceneBook.Sort(scene, record, player));
        }

        int count = all?.Count ?? 0;
        int end = (int)Math.Min(count, (long)_nextPlace + most);
        int took = Math.Max(0, end - _nextPlace) + 1;
        for (; _nextPlace < end; _nextPlace++)
        {
            if (!all[_nextPlace].Created)
            {
                SceneBook.Sort(scene, all[_nextPlace], player);
            }
        }

        if (_nextPlace >= count)
        {
            _nextPlace = 0;
            _nextZone++;
            _restUntil = Time.unscaledTimeAsDouble + RestSeconds;
        }

        return RuleLog.Decision("SceneZones.LookAtZone", took);
    }
}
