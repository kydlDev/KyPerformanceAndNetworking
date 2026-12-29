// PlacesAhead.cs - The files of places on the way of a traveller are read before he is there (STR-25).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The files of places on the way of a traveller are read before he is there, the nearest in time first (STR-25).
///     The game begins about 100 m before; on a slow disk a ship or a wolf is faster. It reads them in the background
///     and gives them back by itself when nobody asks for some time.
/// </summary>
internal static class PlacesAhead
{
    private const float Every = 0.5f;
    private const int MostStarts = 12;
    private const int MostZones = 400;

    private static readonly Func<ZoneSystem, ZoneSystem.ZoneLocation, bool, bool> Poke =
        AccessTools.MethodDelegate<Func<ZoneSystem, ZoneSystem.ZoneLocation, bool, bool>>(
            AccessTools.Method(typeof(ZoneSystem), "PokeCanSpawnLocation"));

    private static readonly Func<ZoneSystem, int, ZoneSystem.ZoneLocation> Find =
        AccessTools.MethodDelegate<Func<ZoneSystem, int, ZoneSystem.ZoneLocation>>(
            AccessTools.Method(typeof(ZoneSystem), "GetLocation", new[] { typeof(int) }));

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly Dictionary<Vector2s, List<(int Kind, Vector3 At)>> Known = new();
    private static Vector3 _place;
    private static float _next;

    internal static void Round(float now)
    {
        if (now >= _next && Player.m_localPlayer != null && !ZNet.instance.IsDedicated())
        {
            Vector3 place = Player.m_localPlayer.transform.position;
            Vector3 speed = (place - _place) / Every;
            _next = now + Every;
            _place = place;
            int wanted = Travels(speed) ? Ask(place, speed) : 0;
            PlaceModelUnits.Ahead.Counter.Count(wanted > 0);
        }

        if (RuleLog.Due("PlacesAhead.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlacesAhead.Round", RuleLog.DetailSeconds, $"PlacesAhead.Round: {Known.Count} zone(s) " +
                                                                      $"known");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PlacesAhead.Forget: {Known.Count} zone(s) known");
        Known.Clear();
        _next = 0f;
        _place = Vector3.zero;
    }

    private static bool Travels(Vector3 speed)
    {
        return RuleLog.Decision("PlacesAhead.Travels", PlacesInReach.Travels(new Vector2(speed.x, speed.z).magnitude));
    }

    private static int Ask(Vector3 place, Vector3 speed)
    {
        int zones = Mathf.CeilToInt(PlacesInReach.Reach / ZoneSystem.c_ZoneSize);
        Vector2s middle = ZoneSystem.GetZone(place);
        var all = new List<(int Kind, Vector3 At)>();
        for (int x = -zones; x <= zones; x++)
        {
            for (int y = -zones; y <= zones; y++)
            {
                all.AddRange(PlacesIn(new Vector2s(middle.x + x, middle.y + y)));
            }
        }

        var coming = all.Select(one => (one.Kind, Seconds: PlacesInReach.Seconds(one.At.x - place.x, one.At.z - place.z,
                speed.x, speed.z))).Where(one => !float.IsPositiveInfinity(one.Seconds)).OrderBy(one => one.Seconds)
            .Select(one => one.Kind).Distinct().Take(MostStarts).Select(kind => Find(ZoneSystem.instance, kind))
            .Where(one => one != null).ToList();
        coming.ForEach(one => Poke(ZoneSystem.instance, one, false));
        return RuleLog.Decision("PlacesAhead.Ask", coming.Count);
    }

    // places somebody has been to are records; the host also knows where the others will be
    private static List<(int Kind, Vector3 At)> PlacesIn(Vector2s zone)
    {
        if (!Known.TryGetValue(zone, out List<(int Kind, Vector3 At)> places))
        {
            Tidy();
            List<ZDO> records = Sectors(ZDOMan.instance)[ZoneSystem.SectorToIndex(zone).Sector];
            places = (records ?? new List<ZDO>())
                .Select(record => (record.GetInt(ZDOVars.s_location), record.GetPosition()))
                .Where(one => one.Item1 != 0).ToList();
            if (ZoneSystem.instance.m_locationInstances.TryGetValue(zone, out ZoneSystem.LocationInstance planned))
            {
                places.Add((planned.m_location.Hash, planned.m_position));
            }

            // a player hears of far places only when he comes nearer
            if (places.Count > 0 || ZNet.instance.IsServer())
            {
                Known[zone] = places;
            }
        }

        return RuleLog.Decision("PlacesAhead.PlacesIn", places);
    }

    private static void Tidy()
    {
        if (Known.Count >= MostZones)
        {
            Known.Clear();
        }

        RuleLog.Decision("PlacesAhead.Tidy", Known.Count);
    }
}
