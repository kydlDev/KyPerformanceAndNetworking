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

    // from the feet of an animal to the middle of its floor, over the corner
    private const float EdgeMetres = FloorsNeeded.Reach * 1.5f;

    // the player's own patience is shorter than that
    private const double Longest = 40d;

    private static readonly AccessTools.FieldRef<ZoneSystem, HashSet<Vector2s>> Generated =
        AccessTools.FieldRefAccess<ZoneSystem, HashSet<Vector2s>>("m_generatedZones");

    private static readonly Dictionary<ZNetPeer, Question> Waiting = new();
    private static readonly List<ZDO> Records = new();
    private static float _nextLook;

    internal static void Ask(ZNetPeer peer, int question, Vector3 place)
    {
        Waiting[peer] = new Question
        {
            AskedAt = Time.time,
            Number = question,
            Place = place,
            Until = Time.realtimeSinceStartupAsDouble + Longest
        };
        SendTurns.GoesTo(peer, place);
        ModLog.Verbose($"ArrivalDesk.Ask: question {question} about {place}, {Waiting.Count} waiting");
    }

    internal static void Round(float now)
    {
        if (Waiting.Count > 0 && now >= _nextLook)
        {
            _nextLook = now + LookEvery;
            foreach (KeyValuePair<ZNetPeer, Question> one in Waiting.ToList())
            {
                Serve(one.Key, one.Value);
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

    private static void Serve(ZNetPeer peer, Question question)
    {
        bool gone = !peer.m_socket.IsConnected() || Time.realtimeSinceStartupAsDouble > question.Until;
        bool complete = !gone && HasEverything(peer, question);
        if (complete)
        {
            Talk.Send(peer, Arrival.Ability, package =>
            {
                package.Write(question.Number);
                package.Write(question.Reach);
            });
        }

        if (gone || complete)
        {
            Waiting.Remove(peer);
            SendTurns.GoesTo(peer, null);
        }

        if (RuleLog.Due("ArrivalDesk.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalDesk.Serve", RuleLog.DetailSeconds, $"ArrivalDesk.Serve: question " +
                                                                      $"{question.Number}, gone={gone}, " +
                                                                      $"complete={complete}");
        }
    }

    // all land around the place is made, and all he did not have when it was looked at has gone out to him. Animals
    // change ten times a second: while every change counted, a base full of them was never complete (2026-12-27)
    private static bool HasEverything(ZNetPeer peer, Question question)
    {
        ZDOMan.ZDOPeer data = GamePost.PeerOf(peer.m_uid);
        if (question.Owed == null && data != null && IsMade(ZoneSystem.GetZone(question.Place)))
        {
            (question.Owed, question.Reach) = OwedNow(peer, data, question.Place);
        }

        List<ZDOID> owed = question.Owed;
        while (owed is { Count: > 0 } && data != null && HasIt(data, owed[owed.Count - 1], question.AskedAt))
        {
            owed.RemoveAt(owed.Count - 1);
        }

        bool complete = owed is { Count: 0 };
        if (RuleLog.Due("ArrivalDesk.HasEverything", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalDesk.HasEverything", RuleLog.DetailSeconds, $"ArrivalDesk.HasEverything: " +
                                                                              $"{owed?.Count ?? -1} record(s) to go, " +
                                                                              $"returns {complete}");
        }

        return complete;
    }

    private static (List<ZDOID> Owed, float Reach) OwedNow(ZNetPeer peer, ZDOMan.ZDOPeer data, Vector3 place)
    {
        Records.Clear();
        ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(place),
            new SimulationDistance(peer.m_simulationDistance.NearSimulationDistance, 0), Records);
        var near = Records.Where(record => IsNear(record, place) && data.ShouldSend(record) &&
                                           !QuietInsides.Waits(record)).ToList();

        // his screen does not wait for more than that either; the rest follows at once
        bool all = near.Count <= CreationPace.Nearest;
        List<ZDO> first = all
            ? near
            : near.OrderBy(record => Metres(record, place)).Take(CreationPace.Nearest).ToList();

        // an animal at the edge may stand on a floor that is not among them
        float reach = all ? ArrivalRules.Near : Mathf.Max(0f, Metres(first[first.Count - 1], place) - EdgeMetres);
        var owed = first.Select(record => record.m_uid).ToList();
        int looked = Records.Count;
        Records.Clear();
        ModLog.Verbose($"ArrivalDesk.OwedNow: {owed.Count} of {looked} record(s) within {reach:0} m");
        return (owed, reach);
    }

    // it is gone from the world, or it was sent since he asked, or he has its newest state anyway
    private static bool HasIt(ZDOMan.ZDOPeer data, ZDOID id, float askedAt)
    {
        ZDO record = ZDOMan.instance.GetZDO(id);
        bool has = record == null || !data.ShouldSend(record) ||
                   (data.m_zdos.TryGetValue(id, out ZDOMan.ZDOPeer.PeerZDOInfo info) && info.m_syncTime >= askedAt);
        return RuleLog.Decision("ArrivalDesk.HasIt", has);
    }

    private static bool IsNear(ZDO record, Vector3 place)
    {
        return RuleLog.Decision("ArrivalDesk.IsNear", ArrivalRules.MustBeSent(
            record.Type == ZDO.ObjectType.Terrain, Utils.DistanceXZ(record.GetPosition(), place)));
    }

    // the ground counts as right beside him
    private static float Metres(ZDO record, Vector3 place)
    {
        bool ground = record.Type == ZDO.ObjectType.Terrain;
        return RuleLog.Decision("ArrivalDesk.Metres", ground ? 0f : Utils.DistanceXZ(record.GetPosition(), place));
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

    private sealed class Question
    {
        internal float AskedAt { get; set; }

        internal int Number { get; set; }

        /// <summary>What he did not have when it was looked at; null until the land is made.</summary>
        internal List<ZDOID> Owed { get; set; }

        internal Vector3 Place { get; set; }

        /// <summary>So far around the place he has everything when that is gone, in metres.</summary>
        internal float Reach { get; set; } = ArrivalRules.Near;

        internal double Until { get; set; }
    }
}
