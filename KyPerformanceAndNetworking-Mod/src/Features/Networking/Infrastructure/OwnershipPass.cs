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

    // null stands for the server itself
    private static readonly OneByOne<ZDOMan.ZDOPeer> Round = new();

    internal static void Run(ZDOMan man, float seconds)
    {
        List<ZDOMan.ZDOPeer> peers = Peers(man);
        Timer(man) += seconds;
        if (Round.Waiting == 0 && Timer(man) > PauseSeconds)
        {
            Timer(man) = 0f;
            Round.Begin(new ZDOMan.ZDOPeer[] { null }.Concat(peers));
        }

        int share = Round.Waiting > 0 ? Round.Share(seconds) : 0;
        for (int i = 0; i < share; i++)
        {
            Serve(man, peers, Round.Take());
        }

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
    }

    private static void Serve(ZDOMan man, List<ZDOMan.ZDOPeer> peers, ZDOMan.ZDOPeer peer)
    {
        bool here = peer == null || peers.Contains(peer);
        if (peer == null)
        {
            Release(man, ZNet.instance.GetReferencePosition(), ZDOMan.GetSessionID());
        }
        else if (here)
        {
            Release(man, peer.m_peer.m_refPos, peer.m_peer.m_uid);
        }
        else
        {
            // he left while he was waiting
        }

        NetworkingFeature.Ownership.Counter.Count(here);
        if (RuleLog.Due("OwnershipPass.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnershipPass.Serve", RuleLog.DetailSeconds,
                $"OwnershipPass.Serve: the server itself={peer == null}, still here={here}");
        }
    }
}
