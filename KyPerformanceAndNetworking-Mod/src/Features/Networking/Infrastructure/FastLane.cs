// FastLane.cs - Places of moving things also go as small messages that never wait for a lost one (NET-12).

// kydl:read-only-observer - it passes on where a figure is; the game of its owner moves it.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Places of moving things also go as small messages that never wait for a lost one (NET-12). The game sends
///     everything in one row: when one packet is lost, all others stand still until it was sent again. The normal
///     records stay as they are and remain the truth. A fast message carries only place, turn and speed, never items,
///     health or owners, and only between two sides that both have this on. The server passes on what it hears.
/// </summary>
internal static class FastLane
{
    private const int MostTold = 1000;
    internal const string Ability = "fast-1";
    private const float Every = 0.05f;

    // one message has to fit into one packet of the network
    private const int Most = 24;
    private const float Reach = 90f;
    private const float Moved = 0.02f;

    // squared, and false for a place that is no number
    private const float WorldEdge = 1e9f;

    private static readonly AccessTools.FieldRef<ZDO, Vector3> TurnOf =
        AccessTools.FieldRefAccess<ZDO, Vector3>("m_rotation");

    private static readonly AccessTools.FieldRef<ZSyncTransform, uint> SeenBy =
        AccessTools.FieldRefAccess<ZSyncTransform, uint>("m_posRevision");

    private static readonly FastStates<ZDOID, Spot> Heard = new();
    private static readonly Dictionary<ZDOID, Vector3> Told = new();
    private static readonly Dictionary<ZNetPeer, long> ToldUpTo = new();
    private static float _next;

    private static double Now => Time.unscaledTimeAsDouble;

    internal static void Round(float now)
    {
        KeepAhead();
        bool tells = now >= _next && ZNet.instance != null;
        if (tells)
        {
            _next = now + Every;
            Heard.Clean(Now);
            foreach (ZNetPeer gone in ToldUpTo.Keys.Where(peer => !ZNet.instance.GetPeers().Contains(peer)).ToList())
            {
                ToldUpTo.Remove(gone);
            }

            var listeners = ZNet.instance.GetPeers()
                .Where(peer => Talk.Has(peer, Ability) && SteamLine.Of(peer.m_socket) != null).ToList();
            if (listeners.Count > 0)
            {
                List<ZDO> own = OwnMovers();
                listeners.ForEach(peer => Tell(peer, own));
            }
        }

        if (RuleLog.Due("FastLane.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.Round", RuleLog.DetailSeconds, $"FastLane.Round: tells={tells}, " +
                                                                   $"{Heard.All.Count()} state(s) from others");
        }
    }

    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        int count = Mathf.Clamp(package.ReadByte(), 0, Most);
        int taken = 0;
        for (int i = 0; i < count; i++)
        {
            ZDOID id = package.ReadZDOID();
            (ushort Owner, uint Data) state = (package.ReadUShort(), package.ReadUInt());
            Spot spot = ReadSpot(package);
            ZDO record = ZDOMan.instance.GetZDO(id);

            // a player can only tell about what his own PC runs
            bool may = record != null && !record.IsOwner() && spot.Place.sqrMagnitude < WorldEdge;
            may = may && (!ZNet.instance.IsServer() || record.GetOwner() == peer.m_uid);
            if (may && Heard.Take(id, state, (record.OwnerRevision, record.DataRevision), spot, Now))
            {
                Show(record, spot);
                taken++;
            }
        }

        NetworkingFeature.Fast.Counter.Count(taken > 0);
        if (RuleLog.Due("FastLane.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.Take", RuleLog.DetailSeconds, $"FastLane.Take: {taken} of {count} are news");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FastLane.Forget: {Told.Count} own, {ToldUpTo.Count} listener(s)");
        Heard.Clear();
        Told.Clear();
        ToldUpTo.Clear();
        _next = 0f;
    }

    // a normal record that was overtaken on its way brings an older place with it
    private static void KeepAhead()
    {
        int kept = 0;
        foreach (KeyValuePair<ZDOID, FastStates<ZDOID, Spot>.Entry> one in Heard.All)
        {
            ZDO record = ZDOMan.instance?.GetZDO(one.Key);
            if (record != null && !record.IsOwner() && record.GetPosition() != one.Value.Value.Place &&
                FastStates<ZDOID, Spot>.IsAhead(one.Value, record.OwnerRevision, record.DataRevision))
            {
                Show(record, one.Value.Value);
                kept++;
            }
        }

        if (RuleLog.Due("FastLane.KeepAhead", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.KeepAhead", RuleLog.DetailSeconds, $"FastLane.KeepAhead: {kept} kept");
        }
    }

    // none of this counts as a change of the record, so it is never sent on as one and never saved as one
    private static void Show(ZDO record, Spot spot)
    {
        record.InternalSetPosition(spot.Place);
        TurnOf(record) = spot.Turn;
        ZDOExtraData.Set(record.m_uid, ZDOVars.s_velHash, spot.Speed);
        ZNetView thing = ZNetScene.instance == null ? null : ZNetScene.instance.FindInstance(record);
        if (thing != null && thing.TryGetComponent(out ZSyncTransform sync))
        {
            // the figure guesses on from the newest place and not from the time of the last record
            SeenBy(sync) = uint.MaxValue;
        }

        if (RuleLog.Due("FastLane.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.Show", RuleLog.DetailSeconds, $"FastLane.Show: here={thing != null}");
        }
    }

    private static ZDO RecordOf(Character one)
    {
        ZNetView view = one == null || one.IsAttached() ? null : one.GetComponent<ZNetView>();
        return RuleLog.Decision("FastLane.RecordOf", view == null ? null : view.GetZDO());
    }

    private static bool RunsHere(ZDO record)
    {
        bool runs = record != null && record.IsOwner() &&
                    record.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform).IsNone();
        return RuleLog.Decision("FastLane.RunsHere", runs);
    }

    // what this PC runs and what moved: players first, then the rest
    private static List<ZDO> OwnMovers()
    {
        var movers = new List<ZDO>();
        foreach (Character one in Character.GetAllCharacters())
        {
            ZDO record = RecordOf(one);
            if (RunsHere(record) && (!Told.TryGetValue(record.m_uid, out Vector3 last) ||
                                     Vector3.Distance(last, record.GetPosition()) > Moved))
            {
                Told[record.m_uid] = record.GetPosition();
                movers.Insert(one.IsPlayer() ? 0 : movers.Count, record);
            }
        }

        if (Told.Count > MostTold)
        {
            Told.Clear();
        }

        if (RuleLog.Due("FastLane.OwnMovers", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.OwnMovers", RuleLog.DetailSeconds, $"FastLane.OwnMovers: {movers.Count} moved");
        }

        return movers;
    }

    private static void Tell(ZNetPeer peer, List<ZDO> own)
    {
        Vector3 there = peer.GetRefPos();
        bool server = ZNet.instance.IsServer();
        ToldUpTo.TryGetValue(peer, out long upTo);
        List<(ZDO Record, uint Data)> news = own.Where(record => !server || IsNear(record, there))
            .Select(record => (record, record.DataRevision)).ToList();
        long newest = upTo;
        if (server)
        {
            // what one player told goes on to the others
            foreach (KeyValuePair<ZDOID, FastStates<ZDOID, Spot>.Entry> one in Heard.All.Where(one =>
                         one.Value.Order > upTo))
            {
                newest = Math.Max(newest, one.Value.Order);
                ZDO record = ZDOMan.instance.GetZDO(one.Key);
                if (record != null && record.GetOwner() != peer.m_uid && IsNear(record, there))
                {
                    news.Add((record, one.Value.Data));
                }
            }
        }

        ToldUpTo[peer] = newest;
        for (int from = 0; from < news.Count; from += Most)
        {
            List<(ZDO Record, uint Data)> part = news.GetRange(from, Mathf.Min(Most, news.Count - from));
            Talk.SendFast(peer, Ability, package => Write(package, part));
        }

        if (RuleLog.Due("FastLane.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.Tell", RuleLog.DetailSeconds, $"FastLane.Tell: {news.Count} to " +
                                                                  $"{peer.m_playerName}");
        }
    }

    private static bool IsNear(ZDO record, Vector3 there)
    {
        return RuleLog.Decision("FastLane.IsNear", Utils.DistanceXZ(record.GetPosition(), there) < Reach);
    }

    private static void Write(ZPackage package, List<(ZDO Record, uint Data)> news)
    {
        package.Write((byte)news.Count);
        foreach ((ZDO record, uint data) in news)
        {
            Vector3 turn = TurnOf(record);
            Vector3 speed = record.GetVec3(ZDOVars.s_velHash, Vector3.zero);
            package.Write(record.m_uid);
            package.Write(record.OwnerRevision);
            package.Write(data);
            package.Write(record.GetPosition());
            package.Write(SmallNumbers.Angle(turn.x));
            package.Write(SmallNumbers.Angle(turn.y));
            package.Write(SmallNumbers.Angle(turn.z));
            package.Write((ushort)SmallNumbers.Speed(speed.x));
            package.Write((ushort)SmallNumbers.Speed(speed.y));
            package.Write((ushort)SmallNumbers.Speed(speed.z));
        }

        if (RuleLog.Due("FastLane.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.Write", RuleLog.DetailSeconds, $"FastLane.Write: {news.Count} in " +
                                                                   $"{package.Size()} bytes");
        }
    }

    private static Spot ReadSpot(ZPackage package)
    {
        var spot = new Spot
        {
            Place = package.ReadVector3(),
            Turn = new Vector3(SmallNumbers.Angle(package.ReadUShort()), SmallNumbers.Angle(package.ReadUShort()),
                SmallNumbers.Angle(package.ReadUShort())),
            Speed = new Vector3(SmallNumbers.Speed((short)package.ReadUShort()),
                SmallNumbers.Speed((short)package.ReadUShort()), SmallNumbers.Speed((short)package.ReadUShort()))
        };
        if (RuleLog.Due("FastLane.ReadSpot", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FastLane.ReadSpot", RuleLog.DetailSeconds, $"FastLane.ReadSpot: {spot.Place}");
        }

        return spot;
    }

    private record struct Spot
    {
        internal Vector3 Place, Turn, Speed;
    }
}
