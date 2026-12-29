// Broadcasts.cs - The server passes a message about one object only on to players who can have it (NET-14).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The server passes a message about one object only on to players who can have it (NET-14). The game sends it to
///     everybody, and every game without the object drops it.
/// </summary>
internal static class Broadcasts
{
    private const long Everybody = 0L;

    // a damage number is only shown within 30 metres, but sent to everybody
    private static readonly int DamageNumber = "RPC_DamageText".GetStableHashCode();

    private static readonly AccessTools.FieldRef<ZRoutedRpc, bool> IsServer =
        AccessTools.FieldRefAccess<ZRoutedRpc, bool>("m_server");

    private static readonly AccessTools.FieldRef<ZRoutedRpc, List<ZNetPeer>> Peers =
        AccessTools.FieldRefAccess<ZRoutedRpc, List<ZNetPeer>>("m_peers");

    private static readonly LastPlaces Places = new();

    internal static void Forget()
    {
        ModLog.Verbose($"Broadcasts.Forget: a jump counts for {LastPlaces.KeepSeconds:0}s");
        Places.Clear();
    }

    /// <summary>Expected outcome: true when the message was passed on here; false leaves it to the game.</summary>
    internal static bool TryPass(ZRoutedRpc routed, ZRoutedRpc.RoutedRPCData data)
    {
        ZDO target = IsServer(routed) && data.m_targetPeerID == Everybody && !data.m_targetZDO.IsNone()
            ? ZDOMan.instance.GetZDO(data.m_targetZDO)
            : null;
        bool own = target != null;
        if (own)
        {
            Pass(Peers(routed), data, target.GetPosition(), target.Distant);
        }
        else if (data.m_methodHash == DamageNumber && IsServer(routed) && data.m_targetPeerID == Everybody)
        {
            own = true;
            Pass(Peers(routed), data, PlaceOfNumber(data), false);
        }
        else
        {
            own = IsServer(routed) && data.m_targetPeerID == Everybody && DestroyedNews.TryPass(Peers(routed), data);
        }

        if (RuleLog.Due("Broadcasts.TryPass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Broadcasts.TryPass", RuleLog.DetailSeconds,
                $"Broadcasts.TryPass: message={data.m_methodHash}, about a known near object={own}");
        }

        return own;
    }

    // "seen from afar": he has such an object also in the zones behind the near ones
    private static void Pass(List<ZNetPeer> peers, ZRoutedRpc.RoutedRPCData data, Vector3 place, bool seenFromAfar)
    {
        Vector2s zone = ZoneSystem.GetZone(place);
        int ownView = ViewOf(ZNet.instance.GetSyncedSimulationDistance(), seenFromAfar);
        ZPackage package = null;
        int sent = 0;
        foreach (ZNetPeer peer in peers)
        {
            if (peer.m_uid == data.m_senderPeerID || !peer.IsReady())
            {
                continue;
            }

            bool matters = CanHave(peer, zone, Mathf.Max(ownView, ViewOf(peer.m_simulationDistance, seenFromAfar)));
            ConnectionUnits.Broadcast.Counter.Count(matters);
            if (matters)
            {
                package ??= Pack(data);
                peer.m_rpc.Invoke("RoutedRPC", package);
                sent++;
            }
        }

        if (RuleLog.Due("Broadcasts.Pass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Broadcasts.Pass", RuleLog.DetailSeconds,
                $"Broadcasts.Pass: message={data.m_methodHash}, sent to {sent} of {peers.Count} player(s)");
        }
    }

    private static int ViewOf(SimulationDistance distance, bool seenFromAfar)
    {
        int zones = seenFromAfar ? distance.TotalSimulationDistance : distance.NearSimulationDistance;
        return RuleLog.Decision("Broadcasts.ViewOf", zones);
    }

    // from a copy, because the message itself is read again later
    private static Vector3 PlaceOfNumber(ZRoutedRpc.RoutedRPCData data)
    {
        ZPackage number = new ZPackage(data.m_parameters.GetArray()).ReadPackage();
        int kind = number.ReadInt();
        Vector3 place = number.ReadVector3();
        if (RuleLog.Due("Broadcasts.PlaceOfNumber", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Broadcasts.PlaceOfNumber", RuleLog.DetailSeconds,
                $"Broadcasts.PlaceOfNumber: kind {kind} at {place}");
        }

        return place;
    }

    // both the reported place and the character's own must be far away, because one of them can be older
    private static bool CanHave(ZNetPeer peer, Vector2s zone, int view)
    {
        ZDO character = peer.m_characterID.IsNone() ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
        Vector2s here = ZoneSystem.GetZone(peer.m_refPos);
        bool jumped = Places.CameFrom(peer.m_uid, here.x, here.y, Time.realtimeSinceStartupAsDouble, out int oldX,
            out int oldY);
        bool can = BroadcastReach.Matters(here.x - zone.x, here.y - zone.y, view) ||
                   (jumped && BroadcastReach.Matters(oldX - zone.x, oldY - zone.y, view));
        can = can || (character != null && Near(character.GetPosition(), zone, view));
        if (RuleLog.Due("Broadcasts.CanHave", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Broadcasts.CanHave", RuleLog.DetailSeconds,
                $"Broadcasts.CanHave: {peer.m_playerName}, character known={character != null} -> {can}");
        }

        return can;
    }

    private static bool Near(Vector3 place, Vector2s zone, int view)
    {
        Vector2s own = ZoneSystem.GetZone(place);
        bool near = BroadcastReach.Matters(own.x - zone.x, own.y - zone.y, view);
        if (RuleLog.Due("Broadcasts.Near", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Broadcasts.Near", RuleLog.DetailSeconds, $"Broadcasts.Near: zone {own.x}/{own.y} -> {near}");
        }

        return near;
    }

    private static ZPackage Pack(ZRoutedRpc.RoutedRPCData data)
    {
        var package = new ZPackage();
        data.Serialize(package);
        if (RuleLog.Due("Broadcasts.Pack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Broadcasts.Pack", RuleLog.DetailSeconds, $"Broadcasts.Pack: {package.Size()}B");
        }

        return package;
    }
}
