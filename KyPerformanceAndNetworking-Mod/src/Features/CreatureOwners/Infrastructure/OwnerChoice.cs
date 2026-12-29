// OwnerChoice.cs - The server looks which player is the best one to run each creature (OWN-01, OWN-09, OWN-10).

// kydl:read-only-observer - it chooses who runs a creature; the game moves it the same way there.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;

/// <summary>
///     The server looks which player is the best one to run each creature (OWN-01, OWN-09, OWN-10). Only wild creatures
///     that at least two players have near them; everything else keeps its owner.
/// </summary>
internal static class OwnerChoice
{
    private const float PassSeconds = 2f;
    private const int PerFrame = 20;

    // a creature that moves has news all the time: the last few may still be on their way to a player
    private const uint FewNews = 10;

    private static readonly Dictionary<int, bool> Kinds = new();
    private static readonly HashSet<ZDO> Seen = new();
    private static readonly Queue<ZDO> Turns = new();
    private static readonly CalmMoves<ZDOID> Calm = new();
    private static readonly MoveLimits Limits = new();
    private static readonly Dictionary<long, int> Runs = new();
    private static float _nextPass;
    private static List<(long Id, Vector3 Place, double Delay, bool Silent, ZDOMan.ZDOPeer Peer)> _players = new();

    /// <summary>The ownership pass has just gone through everything around a player.</summary>
    internal static void See(List<ZDO> around)
    {
        int before = Seen.Count;
        foreach (ZDO record in around)
        {
            if (record.HasOwner() && IsCreature(record.GetPrefab()))
            {
                Seen.Add(record);
            }
        }

        if (RuleLog.Due("OwnerChoice.See", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.See", RuleLog.DetailSeconds, $"OwnerChoice.See: {Seen.Count - before} more " +
                                                                    $"creature(s)");
        }
    }

    /// <summary>It really changed hands: now it stays for a while.</summary>
    internal static void Moved(ZDOID creature, long from)
    {
        Calm.Moved(creature, from, Time.realtimeSinceStartupAsDouble);
        ModLog.Verbose($"OwnerChoice.Moved: {creature} from {from}");
    }

    internal static void Round(float now)
    {
        if (ZNet.instance.IsServer() && now >= _nextPass)
        {
            _nextPass = now + PassSeconds;
            BeginPass();
        }

        for (int i = 0; i < PerFrame && Turns.Count > 0; i++)
        {
            Judge(Turns.Dequeue());
        }

        if (RuleLog.Due("OwnerChoice.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.Round", RuleLog.DetailSeconds, $"OwnerChoice.Round: at {now:0}s, " +
                                                                      $"{Turns.Count} waiting");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OwnerChoice.Forget: {Seen.Count} seen, {Turns.Count} waiting");
        Seen.Clear();
        Turns.Clear();
        Calm.Clear();
        Runs.Clear();
        Kinds.Clear();
        _players.Clear();
        _nextPass = 0f;
    }

    private static void BeginPass()
    {
        _players = Players();
        Limits.NextPass();
        Runs.Clear();
        Turns.Clear();

        // all silent at once means that the server itself stood still
        bool useful = _players.Count > 1 && _players.Exists(player => !player.Silent);
        foreach (ZDO record in Seen.Where(record => record.IsValid() && record.HasOwner()))
        {
            Runs.TryGetValue(record.GetOwner(), out int runs);
            Runs[record.GetOwner()] = runs + 1;
            if (useful)
            {
                Turns.Enqueue(record);
            }
        }

        Seen.Clear();
        Calm.Tidy(Time.realtimeSinceStartupAsDouble);
        if (RuleLog.Due("OwnerChoice.BeginPass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.BeginPass", RuleLog.DetailSeconds, $"OwnerChoice.BeginPass: {_players.Count} " +
                                                                          $"player(s), {Turns.Count} creature(s)");
        }
    }

    private static void Judge(ZDO record)
    {
        bool there = record.IsValid() && record.HasOwner() && !record.GetBool(ZDOVars.s_tamed);
        List<PlayerPc> players = there
            ? _players.Select(player => View(player, record)).ToList()
            : new List<PlayerPc>();
        PlayerPc owner = players.FirstOrDefault(player => player.Id == record.GetOwner());
        bool moved = false;

        if (players.Count > 0)
        {
            BadCompany.Look(players);
        }

        // with one player near it there is nothing to improve
        if (owner.Id != 0L && players.Count(player => player.Distance < OwnerScore.Far) > 1)
        {
            (long best, double gain) = BestFor(record, owner, players);
            moved = best != 0L && best != owner.Id && TryMove(record, owner, best, gain);
        }

        CreatureOwnersFeature.Choice.Counter.Count(moved);
        if (RuleLog.Due("OwnerChoice.Judge", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.Judge", RuleLog.DetailSeconds, $"OwnerChoice.Judge: {players.Count} " +
                                                                      $"player(s), moved={moved}");
        }
    }

    // whom it hunts comes before all costs; the least gain, so it does not go back and forth between two players
    private static (long Best, double Gain) BestFor(ZDO record, PlayerPc owner, List<PlayerPc> players)
    {
        long hunted = HuntedFirst.Pick(HuntReports.Of(record), players);
        (long best, double cost) = OwnerScore.Best(players);
        (long Best, double Gain) result = hunted == HuntedFirst.Nobody
            ? (best, OwnerScore.Cost(owner, players) - cost)
            : (hunted, CalmMoves<ZDOID>.Margin);
        if (RuleLog.Due("OwnerChoice.BestFor", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.BestFor", RuleLog.DetailSeconds,
                $"OwnerChoice.BestFor: hunted={hunted}, returns {result}");
        }

        return result;
    }

    private static bool TryMove(ZDO record, PlayerPc owner, long to, double gain)
    {
        double now = Time.realtimeSinceStartupAsDouble;
        bool wanted = Calm.Moves(record.m_uid, to, gain, now) || owner.Silent;
        bool moves = wanted && Limits.Allows(owner.Id, owner.Runs) && HandOver.CanAsk(record, owner.Id) &&
                     HandOver.Begin(record, to, owner.Silent);
        if (moves)
        {
            Limits.Count(owner.Id);
            ModLog.Verbose($"OwnerChoice.TryMove: {record.m_uid} to {to}, gain {gain:0}ms");
        }

        if (RuleLog.Due("OwnerChoice.TryMove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.TryMove", RuleLog.DetailSeconds, $"OwnerChoice.TryMove: wanted={wanted}, " +
                                                                        $"returns {moves}");
        }

        return moves;
    }

    private static PlayerPc View((long Id, Vector3 Place, double Delay, bool Silent, ZDOMan.ZDOPeer Peer) player,
        ZDO record)
    {
        Vector3 place = record.GetPosition();
        Runs.TryGetValue(player.Id, out int runs);
        bool has = player.Peer == null ||
                   (player.Peer.m_zdos.TryGetValue(record.m_uid, out ZDOMan.ZDOPeer.PeerZDOInfo info) &&
                    record.DataRevision - info.m_dataRevision <= FewNews);
        double penalty = PcReports.HealthOf(player.Id).Penalty(Time.realtimeSinceStartupAsDouble);
        if (RuleLog.Due("OwnerChoice.View", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.View", RuleLog.DetailSeconds, $"OwnerChoice.View: {player.Id}, has it={has}, " +
                                                                     $"runs {runs}");
        }

        return new PlayerPc(player.Id, player.Delay, penalty, player.Silent, runs,
            Vector3.Distance(place, player.Place), has && ZNetScene.InActiveArea(place, player.Place));
    }

    private static List<(long Id, Vector3 Place, double Delay, bool Silent, ZDOMan.ZDOPeer Peer)> Players()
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

        if (RuleLog.Due("OwnerChoice.Players", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.Players", RuleLog.DetailSeconds, $"OwnerChoice.Players: returns " +
                                                                        $"{players.Count}");
        }

        return players;
    }

    private static bool IsCreature(int prefab)
    {
        if (!Kinds.TryGetValue(prefab, out bool creature))
        {
            GameObject model = ZNetScene.instance.GetPrefab(prefab);
            creature = model != null && model.GetComponent<BaseAI>() != null && !LeftAlone.Has(prefab);
            Kinds[prefab] = creature;
        }

        if (RuleLog.Due("OwnerChoice.IsCreature", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerChoice.IsCreature", RuleLog.DetailSeconds, $"OwnerChoice.IsCreature: {prefab}, " +
                                                                           $"returns {creature}");
        }

        return creature;
    }
}
