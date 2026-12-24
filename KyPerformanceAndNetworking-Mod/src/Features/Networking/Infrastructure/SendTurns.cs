// SendTurns.cs - Gives the connected players their turns within the frame's time (NET-01, NET-02).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Gives the connected players their turns within the frame's time (NET-01, NET-02).</summary>
internal static class SendTurns
{
    private const double BytesPerKilobyte = 1024d;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    private static readonly Func<ZDOMan, ZDOMan.ZDOPeer, bool, bool> SendZdos =
        AccessTools.MethodDelegate<Func<ZDOMan, ZDOMan.ZDOPeer, bool, bool>>(AccessTools.Method(typeof(ZDOMan),
            "SendZDOs"));

    private static readonly SendSchedule<ZDOMan.ZDOPeer> Schedule = new();
    private static readonly Stopwatch Clock = new();

    /// <summary>Everybody who is due gets a turn, the one who waited longest first, until the time is used
    /// up.</summary>
    internal static void Run(ZDOMan man)
    {
        List<ZDOMan.ZDOPeer> peers = Peers(man);
        if (Schedule.Count > peers.Count)
        {
            Schedule.KeepOnly(peers);
        }

        double now = Time.realtimeSinceStartup;
        double share = ModSettings.UploadLimit.Value * BytesPerKilobyte / Math.Max(1, peers.Count);
        Clock.Restart();
        int turns = 0;
        int next = Schedule.Next(peers, now);
        while (next != SendSchedule<ZDOMan.ZDOPeer>.Nobody && turns < peers.Count)
        {
            int sent = Serve(man, peers[next]);
            Schedule.Served(peers[next], now, SendRules.Interval(peers.Count, sent, share));
            turns++;
            next = Clock.Elapsed.TotalMilliseconds < SendRules.FrameBudgetMs
                ? Schedule.Next(peers, now)
                : SendSchedule<ZDOMan.ZDOPeer>.Nobody;
        }

        if (RuleLog.Due("SendTurns.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Run", RuleLog.DetailSeconds,
                $"SendTurns.Run: players={peers.Count}, turns={turns}, took={Clock.Elapsed.TotalMilliseconds:0.00}ms");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendTurns.Forget: {Schedule.Count} player(s)");
        Schedule.Clear();
    }

    private static int Serve(ZDOMan man, ZDOMan.ZDOPeer peer)
    {
        if (ZNet.instance.IsServer())
        {
            FollowCharacter(man, peer.m_peer);
        }

        int before = SendWindow.RealQueue(peer.m_peer.m_socket);
        bool sent = SendZdos(man, peer, false);
        int bytes = sent ? Math.Max(1, SendWindow.RealQueue(peer.m_peer.m_socket) - before) : 0;
        NetworkingFeature.Sending.Counter.Count(sent);
        if (RuleLog.Due("SendTurns.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurns.Serve", RuleLog.DetailSeconds,
                $"SendTurns.Serve: waiting before={before}B, sent={bytes}B");
        }

        return bytes;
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
