// SendTurns.cs - Gives the connected players their turns within the frame's time (NET-01, NET-02).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Gives the connected players their turns within the frame's time (NET-01, NET-02).</summary>
internal static class SendTurns
{
    // a player farther away than this does not have the object, so nothing about it is urgent for him
    private const float UrgentWithin = 200f;

    // until then somebody waits for more than his last turn could take; a turn comes in every second frame only
    private const double MuchSeconds = 0.5d;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    private static readonly Func<ZDOMan, ZDOMan.ZDOPeer, bool, bool> SendZdos =
        AccessTools.MethodDelegate<Func<ZDOMan, ZDOMan.ZDOPeer, bool, bool>>(AccessTools.Method(typeof(ZDOMan),
            "SendZDOs"));

    private static readonly SendSchedule<ZDOMan.ZDOPeer> Schedule = new();
    private static readonly Stopwatch Clock = new();
    private static ConditionalWeakTable<ZNetPeer, PathAhead> _paths = new();

    // did the last pass end because no more fitted?
    private static bool _usedUp;
    private static bool _noRoom;
    private static double _muchUntil;

    // players behind a loading screen: what is sent is chosen for the place they go to
    private static readonly Dictionary<ZNetPeer, Vector3> Goals = new();

    /// <summary>Where may a player go next? Asked only when everything around him has been sent.</summary>
    internal static Func<ZNetPeer, Vector3?> NextPlace { get; set; }

    /// <summary>
    ///     Everybody who is due gets a turn, the one who waited longest first, until the time is used up.
    /// </summary>
    internal static void Run(ZDOMan man)
    {
        List<ZDOMan.ZDOPeer> peers = Peers(man);
        if (Schedule.Count > peers.Count)
        {
            Schedule.KeepOnly(peers);
        }

        double now = Time.realtimeSinceStartupAsDouble;
        bool arriving = Goals.Count > 0;

        // the rest of a base comes after the loading screen: with 3 ms one packet fitted into a turn (2026-12-27) never
        // on a player's PC, where each of these frames would come late
        bool dedicated = ZNet.instance.IsDedicated();
        double wanted = SendRules.Budget(arriving, dedicated && now < _muchUntil, dedicated && !SpareTime.Tight);
        double budget = peers.Count == 0 ? 0d : SpareTime.Grant(WorkPriority.High, wanted, arriving);
        Clock.Restart();
        int turns = 0;
        int next = Schedule.Next(peers, now);
        while (next != SendSchedule<ZDOMan.ZDOPeer>.Nobody && turns < peers.Count)
        {
            ZDOMan.ZDOPeer peer = peers[next];
            double share = UploadRates.ShareOf(peer.m_peer.m_socket, peers.Count);
            int sent = Serve(man, peer, share, budget);
            Schedule.Served(peer, now, SendRules.Interval(peers.Count, sent, share,
                Schedule.IdleTurns(peer, sent > 0), SpareTime.Tight), sent > 0);
            turns++;
            next = Clock.Elapsed.TotalMilliseconds < budget
                ? Schedule.Next(peers, now)
                : SendSchedule<ZDOMan.ZDOPeer>.Nobody;
        }

        SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        if (RuleLog.Due("SendTurns.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Run", RuleLog.DetailSeconds,
                $"SendTurns.Run: players={peers.Count}, turns={turns}, took={Clock.Elapsed.TotalMilliseconds:0.00} " +
                $"of {budget:0.00}ms");
        }
    }

    /// <summary>The player will be at this place in a moment; without a place he has arrived.</summary>
    internal static void GoesTo(ZNetPeer peer, Vector3? place)
    {
        Goals.Remove(peer);
        if (place != null)
        {
            Goals[peer] = place.Value;
            SendWindow.Hurry(peer.m_socket);
        }

        ModLog.Verbose($"SendTurns.GoesTo: {place}, {Goals.Count} player(s) on their way");
    }

    /// <summary>Where is he on his way to? Expected outcome: null when he is where he is.</summary>
    internal static Vector3? GoalOf(ZNetPeer peer)
    {
        Vector3? place = Goals.TryGetValue(peer, out Vector3 goal) ? goal : null;
        return RuleLog.Decision("SendTurns.GoalOf", place);
    }

    /// <summary>Something for this player cannot wait for his next turn.</summary>
    internal static void Hurry(ZDOMan.ZDOPeer peer)
    {
        Schedule.Hurry(peer, Time.realtimeSinceStartupAsDouble);

        if (RuleLog.Due("SendTurns.Hurry", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Hurry", RuleLog.DetailSeconds, $"SendTurns.Hurry: {peer.m_peer.m_uid}");
        }
    }

    /// <summary>Somebody else takes care of an object now: everybody near it is told at once.</summary>
    internal static void OwnerChanged(ZDO record)
    {
        int near = 0;
        if (ZDOMan.instance != null)
        {
            foreach (ZDOMan.ZDOPeer peer in Peers(ZDOMan.instance))
            {
                if (!ZNet.instance.IsServer() ||
                    Vector3.Distance(peer.m_peer.m_refPos, record.GetPosition()) <= UrgentWithin)
                {
                    Hurry(peer);
                    near++;
                }
            }
        }

        if (RuleLog.Due("SendTurns.OwnerChanged", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.OwnerChanged", RuleLog.DetailSeconds, $"SendTurns.OwnerChanged: near={near}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendTurns.Forget: {Schedule.Count} player(s)");
        Schedule.Clear();
        Goals.Clear();
        SendTally.Forget();
        _muchUntil = 0d;
        _paths = new ConditionalWeakTable<ZNetPeer, PathAhead>();
    }

    private static bool MaySendMore(int passes, int last, int bytes, double share)
    {
        bool more = !_noRoom && SendRules.MaySendMore(passes, _usedUp ? SendRules.GameWindow : last, bytes, share);
        return RuleLog.Decision("SendTurns.MaySendMore", more);
    }

    // only for choosing what to send: the map and the choice of who takes care of what use the real place, returned
    private static Vector3 LookAhead(ZDOMan man, ZNetPeer peer)
    {
        if (ZNet.instance.IsServer())
        {
            FollowCharacter(man, peer);
        }

        Vector3 place = peer.m_refPos;
        if (ZNet.instance.IsServer())
        {
            peer.m_refPos = Goals.TryGetValue(peer, out Vector3 goal) ? goal : place + Ahead(peer, place);
        }

        return RuleLog.Decision("SendTurns.LookAhead", place);
    }

    private static int Serve(ZDOMan man, ZDOMan.ZDOPeer peer, double share, double budget)
    {
        Vector3 place = LookAhead(man, peer.m_peer);

        double began = Clock.Elapsed.TotalMilliseconds;
        int bytes = 0;
        try
        {
            int passes = 0;
            int last = Pass(man, peer);
            bytes = last;
            passes++;
            while (Clock.Elapsed.TotalMilliseconds < budget && MaySendMore(passes, last, bytes, share))
            {
                last = Pass(man, peer);
                bytes += last;
                passes++;
            }

            _muchUntil = _usedUp ? Time.realtimeSinceStartupAsDouble + MuchSeconds : _muchUntil;
            SendTally.Turn(Clock.Elapsed.TotalMilliseconds - began, _usedUp,
                Clock.Elapsed.TotalMilliseconds >= budget, SendWindow.LineOf(peer.m_peer.m_socket)?.Window ?? 0);
            bytes = bytes > 0 ? bytes : Prepare(man, peer);
        }
        finally
        {
            peer.m_peer.m_refPos = place;
        }

        NetworkingFeature.Sending.Counter.Count(bytes > 0);
        if (RuleLog.Due("SendTurns.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Serve", RuleLog.DetailSeconds,
                $"SendTurns.Serve: share={share:0}B/s, sent={bytes}B");
        }

        return bytes;
    }

    // nothing around him waits: the line is free for the place he will probably go to
    private static int Prepare(ZDOMan man, ZDOMan.ZDOPeer peer)
    {
        Vector3? next = ZNet.instance.IsServer() ? NextPlace?.Invoke(peer.m_peer) : null;
        int bytes = 0;
        if (next != null)
        {
            peer.m_peer.m_refPos = next.Value;
            bytes = Pass(man, peer);
        }

        if (RuleLog.Due("SendTurns.Prepare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Prepare", RuleLog.DetailSeconds, $"SendTurns.Prepare: {next}, sent={bytes}B");
        }

        return bytes;
    }

    // one packet, as large as the game allows
    private static int Pass(ZDOMan man, ZDOMan.ZDOPeer peer)
    {
        SendWindow.Extra = Goals.ContainsKey(peer.m_peer) ? SendRules.ArrivalPacket - SendRules.GameWindow : 0;
        int told;
        int before;
        bool sent;
        try
        {
            told = peer.m_peer.m_socket.GetSendQueueSize();
            before = SendWindow.RealQueue(peer.m_peer.m_socket);
            PackedRecords.LastSize = 0;
            sent = SendZdos(man, peer, false);
        }
        finally
        {
            SendWindow.Extra = 0;
        }

        _noRoom = SendRules.HasNoRoom(told);
        int bytes = sent ? Math.Max(1, SendWindow.RealQueue(peer.m_peer.m_socket) - before) : 0;
        _usedUp = SendRules.UsedItsRoom(told, PackedRecords.LastSize);
        SendTally.Pass(PackedRecords.LastSize, bytes);
        if (_usedUp)
        {
            SendWindow.LineOf(peer.m_peer.m_socket)?.WasFull();
        }

        if (RuleLog.Due("SendTurns.Pass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Pass", RuleLog.DetailSeconds,
                $"SendTurns.Pass: waiting before={before}B, sent={bytes}B");
        }

        return bytes;
    }

    private static Vector3 Ahead(ZNetPeer peer, Vector3 place)
    {
        (float x, float z) = _paths.GetOrCreateValue(peer).See(place.x, place.z, Time.realtimeSinceStartupAsDouble);
        if (RuleLog.Due("SendTurns.Ahead", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Ahead", RuleLog.DetailSeconds, $"SendTurns.Ahead: {x:0.0}, {z:0.0}");
        }

        return new Vector3(x, 0f, z);
    }

    // the player reports his position every two seconds; his character's record is as fresh as the last message
    private static void FollowCharacter(ZDOMan man, ZNetPeer peer)
    {
        ZDO character = peer.m_characterID.IsNone() ? null : man.GetZDO(peer.m_characterID);
        Vector3 position = character == null ? peer.m_refPos : character.GetPosition();
        float apart = Vector3.Distance(position, peer.m_refPos);
        if (SendRules.UsesLivePosition(character != null, apart))
        {
            peer.m_refPos = position;
        }

        if (RuleLog.Due("SendTurns.FollowCharacter", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.FollowCharacter", RuleLog.DetailSeconds,
                $"SendTurns.FollowCharacter: character known={character != null}, apart={apart:0.0}m");
        }
    }
}
