// OwnershipPass.cs - The server looks who takes care of what, one player after the other (OWN-02).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The server looks who takes care of what, one player after the other (OWN-02). The game does it for all players
///     in one frame, every two seconds, and goes through everything around each of them. Who gets what is still the
///     game's decision, and so is the order.
/// </summary>
internal static class OwnershipPass
{
    private const float PauseSeconds = 2f;

    private static readonly AccessTools.FieldRef<ZDOMan, float> Timer =
        AccessTools.FieldRefAccess<ZDOMan, float>("m_releaseZDOTimer");

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    private static readonly Action<ZDOMan, Vector3, long> Release =
        AccessTools.MethodDelegate<Action<ZDOMan, Vector3, long>>(AccessTools.Method(typeof(ZDOMan),
            "ReleaseNearbyZDOS"));

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>> Near =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>>("m_tempNearObjects");

    private static readonly OneByOne<Turn> Round = new();
    private static readonly ZoneSteps<long> Steps = new();

    /// <summary>
    ///     The game has just gone through everything around a player: its list, valid only for this call.
    /// </summary>
    internal static Action<List<ZDO>> WentThrough { get; set; }

    internal static void Run(ZDOMan man, float seconds)
    {
        List<ZDOMan.ZDOPeer> peers = Peers(man);
        Timer(man) += seconds;
        if (Round.Waiting == 0 && !OwnershipZones.Busy && Timer(man) > PauseSeconds)
        {
            Timer(man) = 0f;
            Round.Begin(new[] { new Turn(null) }.Concat(peers.Select(peer => new Turn(peer))));
        }

        foreach (ZDOMan.ZDOPeer peer in peers)
        {
            if (HasStepped(peer))
            {
                Round.Add(new Turn(peer));
            }
        }

        int share = Round.Waiting > 0 ? Round.Share(seconds) : 0;
        for (int i = 0; i < share; i++)
        {
            Serve(man, peers, Round.Take());
        }

        OwnershipZones.Run(man, seconds, Tell);
        LeftBehind.Step(man);
        if (RuleLog.Due("OwnershipPass.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipPass.Run", RuleLog.DetailSeconds,
                $"OwnershipPass.Run: players={peers.Count}, now={share}, waiting={Round.Waiting}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"OwnershipPass.Forget: {Round.Waiting} waiting");
        Round.Clear();
        Steps.Clear();
        OwnershipZones.Forget();
        PickOwners.Forget();
    }

    /// <summary>Somebody left: what he took care of finds a new owner in the next frames, not in two seconds.</summary>
    internal static void SomebodyLeft(ZDOMan man)
    {
        Timer(man) = PauseSeconds;
        ModLog.Verbose($"OwnershipPass.SomebodyLeft: {Round.Waiting} waiting, then a new round");
    }

    private static bool HasStepped(ZDOMan.ZDOPeer peer)
    {
        Vector2s zone = ZoneSystem.GetZone(peer.m_peer.m_refPos);
        bool stepped = Steps.Stepped(peer.m_peer.m_uid, zone.x, zone.y);
        if (RuleLog.Due("OwnershipPass.HasStepped", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipPass.HasStepped", RuleLog.DetailSeconds, $"OwnershipPass.HasStepped: {stepped}");
        }

        return stepped;
    }

    // somebody who left while he was waiting gets nothing
    private static void Serve(ZDOMan man, List<ZDOMan.ZDOPeer> peers, Turn turn)
    {
        bool here = turn.Peer == null || peers.Contains(turn.Peer);
        if (here && !OwnershipZones.Takes(man, turn.Place, turn.Player))
        {
            Release(man, turn.Place, turn.Player);
            Tell(man, turn.Place, turn.Player);
        }

        NetworkingFeature.Ownership.Counter.Count(here);
        if (RuleLog.Due("OwnershipPass.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipPass.Serve", RuleLog.DetailSeconds,
                $"OwnershipPass.Serve: the server itself={turn.Peer == null}, still here={here}");
        }
    }

    private static void Tell(ZDOMan man, Vector3 place, long player)
    {
        PickOwners.Take(man, place, player);
        WentThrough?.Invoke(Near(man));
        if (RuleLog.Due("OwnershipPass.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipPass.Tell", RuleLog.DetailSeconds, $"OwnershipPass.Tell: {Near(man).Count} " +
                                                                       $"record(s) around {player}");
        }
    }

    // the places of all players are taken when the round starts, so every turn of a round sees the same picture
    private readonly record struct Turn
    {
        /// <param name="peer">The player; null stands for the server itself.</param>
        internal Turn(ZDOMan.ZDOPeer peer)
        {
            Peer = peer;
            Place = peer == null ? ZNet.instance.GetReferencePosition() : peer.m_peer.m_refPos;
            Player = peer == null ? ZDOMan.GetSessionID() : peer.m_peer.m_uid;
            if (RuleLog.Due("OwnershipPass.Turn", RuleLog.DetailSeconds))
            {
                RuleLog.Every("OwnershipPass.Turn", RuleLog.DetailSeconds, $"OwnershipPass.Turn: at {Place}");
            }
        }

        internal ZDOMan.ZDOPeer Peer { get; }

        internal Vector3 Place { get; }

        internal long Player { get; }
    }
}
