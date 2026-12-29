// SendList.cs - What the server still has to send to each player, without going through every record (NET-06).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     What the server still has to send to each player, without going through every record (NET-06). The game asks for
///     all records around a player and then keeps the ones he does not have yet; it gets only those here, so all that
///     follows is still the game's own way.
/// </summary>
internal static class SendList
{
    // one round of the check over all zones of a player takes about 15 seconds at 20 turns a second
    private const int TurnsPerRound = 300;

    // a turn has many packets while a whole city goes out, and a zone of a city takes long to look at
    private const int PacketsPerLook = 8;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    private static readonly Dictionary<ZDOMan.ZDOPeer, Player> Players = new();
    private static readonly List<ZDO> Near = new();
    private static readonly List<ZDO> Far = new();
    private static ZDOMan.ZDOPeer _asked;
    private static long _missed;

    /// <summary>The list for a player is complete, and somebody may still take something out.</summary>
    internal static Action<ZDOMan.ZDOPeer, List<ZDO>> Collected { get; set; }

    /// <summary>The game is about to collect the records for this player.</summary>
    internal static void Begin(ZDOMan.ZDOPeer peer)
    {
        _asked = ZNet.instance.IsServer() ? peer : null;
        if (RuleLog.Due("SendList.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.Begin", RuleLog.DetailSeconds, $"SendList.Begin: server={_asked != null}");
        }
    }

    internal static void End()
    {
        if (RuleLog.Due("SendList.End", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.End", RuleLog.DetailSeconds, $"SendList.End: asked={_asked != null}");
        }

        _asked = null;
    }

    /// <summary>
    ///     The game asks for the records around a place. Expected outcome: true when it was asked for a player's send
    ///     list; then ours is ready.
    /// </summary>
    internal static bool Prepare(ZDOMan man, Vector2s zone, SimulationDistance distance)
    {
        bool ours = _asked != null;
        if (ours)
        {
            Near.Clear();
            Far.Clear();
            ForgetWhoLeft(Peers(man));
            Fill(man, _asked, zone, distance);
        }

        if (RuleLog.Due("SendList.Prepare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.Prepare", RuleLog.DetailSeconds, $"SendList.Prepare: returns {ours}");
        }

        return ours;
    }

    /// <summary>Our lists instead of the game's.</summary>
    internal static void HandOver(List<ZDO> near, List<ZDO> far)
    {
        near.AddRange(Near);
        (far ?? near).AddRange(Far);
        if (RuleLog.Due("SendList.HandOver", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.HandOver", RuleLog.DetailSeconds,
                $"SendList.HandOver: {Near.Count} near, {Far.Count} far");
        }
    }

    /// <summary>Check mode: the game's lists, without what the player already has, must be ours.</summary>
    internal static void Compare(List<ZDO> near, List<ZDO> far)
    {
        ZDOMan.ZDOPeer peer = _asked;
        var gameNear = new HashSet<ZDO>(near.Where(peer.ShouldSend));
        var gameFar = new HashSet<ZDO>(far.Where(peer.ShouldSend));
        bool same = gameNear.SetEquals(Near) && gameFar.SetEquals(Far);
        SendingUnits.List.Compare(same,
            $"near {Near.Count} for the game's {gameNear.Count}, far {Far.Count} for the game's {gameFar.Count}");
        if (RuleLog.Due("SendList.Compare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.Compare", RuleLog.DetailSeconds, $"SendList.Compare: same={same}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SendList.Forget: {Players.Count} player(s), {_missed} record(s) were missed in this world");
        foreach (Player player in Players.Values)
        {
            player.Owed.Leave();
        }

        Players.Clear();
        _asked = null;
        _missed = 0L;
    }

    private static void Fill(ZDOMan man, ZDOMan.ZDOPeer peer, Vector2s zone, SimulationDistance distance)
    {
        if (!Players.TryGetValue(peer, out Player player))
        {
            player = new Player(new OwedRecords<ZDO>(Changes.Zones), new PeerRecords(man, peer));
            Players[peer] = player;
        }

        if (!player.IsAt(zone, distance))
        {
            player.Owed.Surround(ZonesAroundPlayer.Of(zone, distance));
        }

        player.Owed.MayShorten = !CheckMode.On;
        player.Owed.Collect(player.View, Near, Far);
        player.Packets++;
        bool looks = !player.Owed.IsShort || player.Packets % PacketsPerLook == 0;
        int missed = looks ? player.Owed.Check(player.View, 1 + player.Owed.Zones / TurnsPerRound) : 0;
        if (missed > 0)
        {
            Repair(player, missed);
        }

        SendingUnits.List.Counter.Count(Near.Count + Far.Count > 0);
        if (RuleLog.Due("SendList.Fill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.Fill", RuleLog.DetailSeconds,
                $"SendList.Fill: {peer.m_peer.m_playerName}, zone {zone.x}/{zone.y}, {player.Owed.Zones} zone(s), " +
                $"{player.Owed.Waiting} waiting, missed={missed}");
        }
    }

    // a record the change tracker did not tell about: the player gets it now, and it must be found out why
    private static void Repair(Player player, int missed)
    {
        _missed += missed;
        Near.Clear();
        Far.Clear();
        player.Owed.Collect(player.View, Near, Far);
        ModLog.Warn($"NET-06: the check found {missed} record(s) that the change tracker did not tell about, " +
                    $"{_missed} in this world. They are sent now.");
    }

    private static void ForgetWhoLeft(List<ZDOMan.ZDOPeer> peers)
    {
        if (Players.Count > peers.Count)
        {
            foreach (ZDOMan.ZDOPeer gone in Players.Keys.Where(peer => !peers.Contains(peer)).ToList())
            {
                Players[gone].Owed.Leave();
                Players.Remove(gone);
            }
        }

        if (RuleLog.Due("SendList.ForgetWhoLeft", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendList.ForgetWhoLeft", RuleLog.DetailSeconds,
                $"SendList.ForgetWhoLeft: {Players.Count} of {peers.Count} known");
        }
    }

    private sealed class Player
    {
        private SimulationDistance _distance;
        private bool _known;
        private Vector2s _zone;

        internal Player(OwedRecords<ZDO> owed, PeerRecords view)
        {
            Owed = owed;
            View = view;
            ModLog.Verbose($"SendList.Player: made, {owed.Zones} zone(s)");
        }

        internal OwedRecords<ZDO> Owed { get; }

        internal PeerRecords View { get; }

        internal int Packets { get; set; }

        /// <summary>Is he still where he was? Remembers the place in any case.</summary>
        internal bool IsAt(Vector2s zone, SimulationDistance distance)
        {
            bool same = _known && _zone.x == zone.x && _zone.y == zone.y && _distance.Equals(distance);
            _known = true;
            _zone = zone;
            _distance = distance;
            if (RuleLog.Due("SendList.Player.IsAt", RuleLog.DetailSeconds))
            {
                RuleLog.Every("SendList.Player.IsAt", RuleLog.DetailSeconds, $"SendList.Player.IsAt: returns {same}");
            }

            return same;
        }
    }
}
