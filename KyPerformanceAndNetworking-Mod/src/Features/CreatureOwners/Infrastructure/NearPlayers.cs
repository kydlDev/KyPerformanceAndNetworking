// NearPlayers.cs - All players of a server, and how well each of them could run a creature (OWN-01, OWN-09).

// kydl:read-only-observer - it only asks where creatures and players are.

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>All players of a server, and how well each of them could run a creature (OWN-01, OWN-09).</summary>
internal static class NearPlayers
{
    // a creature that moves has news all the time: the last few may still be on their way to a player
    private const uint FewNews = 10;

    internal static PlayerPc View((long Id, Vector3 Place, double Delay, bool Silent, ZDOMan.ZDOPeer Peer) player,
        ZDO record, int runs)
    {
        Vector3 place = record.GetPosition();
        bool has = player.Peer == null ||
                   (player.Peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info) &&
                    record.DataRevision - info.m_dataRevision <= FewNews);
        double penalty = PcReports.HealthOf(player.Id).Penalty(Time.realtimeSinceStartupAsDouble);
        if (RuleLog.Due("NearPlayers.View", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearPlayers.View", RuleLog.DetailSeconds, $"NearPlayers.View: {player.Id}, has it={has}, " +
                                                                     $"runs {runs}");
        }

        return new PlayerPc(player.Id, player.Delay, penalty, player.Silent, runs,
            Vector3.Distance(place, player.Place), has && ZNetScene.InActiveArea(place, player.Place));
    }

    internal static List<(long Id, Vector3 Place, double Delay, bool Silent, ZDOMan.ZDOPeer Peer)> All()
    {
        var players = new List<(long Id, Vector3 Place, double Delay, bool Silent, ZDOMan.ZDOPeer Peer)>();
        foreach (ZNetPeer peer in ZNet.instance.GetPeers()
                     .Where(peer => peer.IsReady() && !peer.m_characterID.IsNone()))
        {
            players.Add((peer.m_uid, peer.m_refPos, PcReports.DelayOf(peer), PcReports.IsSilent(peer),
                GamePost.PeerOf(peer.m_uid)));
        }

        // a player who hosts has no way to the server
        if (Player.m_localPlayer != null)
        {
            players.Add((ZDOMan.GetSessionID(), ZNet.instance.GetReferencePosition(), 0d, false, null));
        }

        if (RuleLog.Due("NearPlayers.All", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearPlayers.All", RuleLog.DetailSeconds, $"NearPlayers.All: returns {players.Count}");
        }

        return players;
    }
}
