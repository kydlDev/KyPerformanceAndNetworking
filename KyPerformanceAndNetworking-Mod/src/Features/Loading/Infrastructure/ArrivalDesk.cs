// ArrivalDesk.cs - The server tells a player when it has sent him everything near the place he goes to (STR-17).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>The server tells a player when it has sent him everything near the place he goes to (STR-17).</summary>
internal static class ArrivalDesk
{
    private const float LookEvery = 0.2f;

    // the player's own patience is shorter than that
    private const double Longest = 40d;

    private static readonly AccessTools.FieldRef<ZoneSystem, HashSet<Vector2s>> Generated =
        AccessTools.FieldRefAccess<ZoneSystem, HashSet<Vector2s>>("m_generatedZones");

    private static readonly Dictionary<ZNetPeer, (int Question, Vector3 Place, double Until)> Waiting = new();
    private static readonly List<ZDO> Records = new();
    private static float _nextLook;

    internal static void Ask(ZNetPeer peer, int question, Vector3 place)
    {
        Waiting[peer] = (question, place, Time.realtimeSinceStartupAsDouble + Longest);
        SendTurns.GoesTo(peer, place);
        ModLog.Verbose($"ArrivalDesk.Ask: question {question} about {place}, {Waiting.Count} waiting");
    }

    internal static void Round(float now)
    {
        if (Waiting.Count > 0 && now >= _nextLook)
        {
            _nextLook = now + LookEvery;
            foreach (KeyValuePair<ZNetPeer, (int Question, Vector3 Place, double Until)> one in Waiting.ToList())
            {
                Serve(one.Key, one.Value.Question, one.Value.Place, one.Value.Until);
            }
        }

        if (RuleLog.Due("ArrivalDesk.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalDesk.Round", RuleLog.DetailSeconds, $"ArrivalDesk.Round: at {now:0}s, " +
                                                                      $"{Waiting.Count} waiting");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ArrivalDesk.Forget: {Waiting.Count} waiting");
        Waiting.Clear();
        _nextLook = 0f;
    }

    private static void Serve(ZNetPeer peer, int question, Vector3 place, double until)
    {
        bool gone = !peer.m_socket.IsConnected() || Time.realtimeSinceStartupAsDouble > until;
        bool complete = !gone && HasEverything(peer, place);
        if (complete)
        {
            Talk.Send(peer, Arrival.Ability, package => package.Write(question));
        }

        if (gone || complete)
        {
            Waiting.Remove(peer);
            SendTurns.GoesTo(peer, null);
        }

        if (RuleLog.Due("ArrivalDesk.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalDesk.Serve", RuleLog.DetailSeconds, $"ArrivalDesk.Serve: question {question}, " +
                                                                      $"gone={gone}, complete={complete}");
        }
    }

    // all land around the place is made, and nothing about it waits to be sent to him, wherever he is now
    private static bool HasEverything(ZNetPeer peer, Vector3 place)
    {
        ZDOMan.ZDOPeer data = GamePost.PeerOf(peer.m_uid);
        Vector2s zone = ZoneSystem.GetZone(place);
        bool made = data != null && IsMade(zone);
        Records.Clear();
        if (made)
        {
            ZDOMan.instance.FindSectorObjects(zone,
                new SimulationDistance(peer.m_simulationDistance.NearSimulationDistance, 0), Records);
        }

        bool complete = made && !Records.Exists(record => IsNear(record, place) &&
                                                          data.ShouldSend(record) && !QuietInsides.Waits(record));
        if (RuleLog.Due("ArrivalDesk.HasEverything", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalDesk.HasEverything", RuleLog.DetailSeconds, $"ArrivalDesk.HasEverything: " +
                                                                              $"made={made}, {Records.Count} " +
                                                                              $"record(s), returns {complete}");
        }

        return complete;
    }

    private static bool IsNear(ZDO record, Vector3 place)
    {
        return RuleLog.Decision("ArrivalDesk.IsNear", ArrivalRules.MustBeSent(
            record.Type == ZDO.ObjectType.Terrain, Utils.DistanceXZ(record.GetPosition(), place)));
    }

    private static bool IsMade(Vector2s zone)
    {
        HashSet<Vector2s> made = Generated(ZoneSystem.instance);
        bool all = Enumerable.Range(-1, 3).All(x => Enumerable.Range(-1, 3).All(y =>
            made.Contains(new Vector2s(zone.x + x, zone.y + y))));
        if (RuleLog.Due("ArrivalDesk.IsMade", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalDesk.IsMade", RuleLog.DetailSeconds, $"ArrivalDesk.IsMade: {zone.x}/{zone.y}, " +
                                                                       $"returns {all}");
        }

        return all;
    }
}
