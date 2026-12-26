// QuietInsides.cs - What is inside a dungeon is sent when somebody comes near its entrance (NET-30).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     What is inside a dungeon is sent when somebody comes near its entrance (NET-30). The game sends every chest,
///     bone pile and creature in it to everybody within about 150 m, and each PC creates and runs them, although nobody
///     is inside. Only the server decides, so it helps players without the mod too. As soon as one player is near, all
///     players get everything, so an object never has an owner who does not know it.
/// </summary>
internal static class QuietInsides
{
    private const float LookSeconds = 0.5f;

    private static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> FindObjects =
        AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
            AccessTools.Method(typeof(ZDOMan), "FindObjects"));

    private static readonly AwakeInsides Awake = new();
    private static readonly List<ZDO> Found = new();
    private static readonly HashSet<ZoneSystem.SectorIndex> Visited = new();
    private static float _nextLook;
    private static bool _knows;

    // where the lists are compared with the game's, nothing may be left out
    private static bool Works => _knows && !CheckMode.On && LifecycleRules.IsAttached(NetworkingFeature.Insides.State);

    /// <summary>For the send list of any player: does this record wait until somebody comes near?</summary>
    internal static bool Waits(ZDO record)
    {
        Vector3 place = record.GetPosition();
        bool waits = false;
        if (place.y > AwakeInsides.InsideFrom && Works)
        {
            Vector2s zone = ZoneSystem.GetZone(place);
            waits = !Awake.IsAwake(zone.x, zone.y);
            NetworkingFeature.Insides.Counter.Count(waits);
        }

        return RuleLog.Decision("QuietInsides.Waits", waits);
    }

    internal static void Round(float now)
    {
        if (now >= _nextLook && ZNet.instance.IsServer() && ZDOMan.instance != null)
        {
            _nextLook = now + LookSeconds;
            _knows = true;
            foreach ((int x, int y) in Awake.Players(Zones()))
            {
                Wake(new Vector2s(x, y));
            }
        }

        if (RuleLog.Due("QuietInsides.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietInsides.Round", RuleLog.DetailSeconds, $"QuietInsides.Round: {Awake.Count} zone(s) " +
                                                                       $"awake, knows={_knows}");
        }
    }

    /// <summary>Everything counts again: the lists of all players are made anew.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"QuietInsides.Forget: {Awake.Count} zone(s) awake");
        bool used = _knows;
        _knows = false;
        _nextLook = 0f;
        Awake.Clear();
        if (used)
        {
            SendList.Forget();
        }
    }

    // the places players are at, and the ones they are on their way to
    private static HashSet<(int X, int Y)> Zones()
    {
        var places = ZNet.instance.GetPeers().Where(peer => peer.IsReady())
            .SelectMany(peer => new[] { peer.m_refPos, SendTurns.GoalOf(peer) ?? peer.m_refPos }).ToList();
        if (Player.m_localPlayer != null)
        {
            places.Add(ZNet.instance.GetReferencePosition());
        }

        if (RuleLog.Due("QuietInsides.Zones", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietInsides.Zones", RuleLog.DetailSeconds, $"QuietInsides.Zones: {places.Count} place(s)");
        }

        IEnumerable<Vector2s> zones = places.Select(ZoneSystem.GetZone);
        return new HashSet<(int X, int Y)>(zones.Select(zone => ((int)zone.x, (int)zone.y)));
    }

    // the lists only look at what changed, so everything inside counts as changed now
    private static void Wake(Vector2s zone)
    {
        Found.Clear();
        Visited.Clear();
        FindObjects(ZDOMan.instance, zone, Found, Visited);
        int inside = 0;
        foreach (ZDO record in Found.Where(record => record.GetPosition().y > AwakeInsides.InsideFrom))
        {
            Changes.Changed(record);
            inside++;
        }

        Found.Clear();
        if (inside > 0)
        {
            ModLog.Verbose($"QuietInsides.Wake: zone {zone.x}/{zone.y}, {inside} record(s) inside");
        }

        if (RuleLog.Due("QuietInsides.Wake", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietInsides.Wake", RuleLog.DetailSeconds, $"QuietInsides.Wake: {inside} record(s)");
        }
    }
}
