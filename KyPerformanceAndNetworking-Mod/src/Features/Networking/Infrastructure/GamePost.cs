// GamePost.cs - The game's side of the delivery of messages to owners (OWN-06, OWN-07).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>The game's side of the delivery of messages to owners (OWN-06, OWN-07).</summary>
internal sealed class GamePost : IPost<ZRoutedRpc.RoutedRPCData, ZDOID>
{
    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDOMan.ZDOPeer>> Peers =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDOMan.ZDOPeer>>("m_peers");

    private static readonly Action<ZRoutedRpc, ZRoutedRpc.RoutedRPCData> Route =
        AccessTools.MethodDelegate<Action<ZRoutedRpc, ZRoutedRpc.RoutedRPCData>>(
            AccessTools.Method(typeof(ZRoutedRpc), "RouteRPC"));

    public long Self => ZDOMan.GetSessionID();

    public bool IsServer => ZNet.instance.IsServer();

    // the server sent its settings, so it has the mod
    public bool ServerDelivers => IsServer || !ModSync.Sync.IsSourceOfTruth;

    public long OwnerOf(ZDOID about)
    {
        ZDO record = ZDOMan.instance.GetZDO(about);
        long owner = record == null || !record.HasOwner() ? 0L : record.GetOwner();
        if (RuleLog.Due("GamePost.OwnerOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GamePost.OwnerOf", RuleLog.DetailSeconds, $"GamePost.OwnerOf: {about}, returns {owner}");
        }

        return owner;
    }

    public bool IsHere(ZDOID about)
    {
        ZDO record = ZDOMan.instance.GetZDO(about);
        bool here = record != null && ZNetScene.instance.FindInstance(record) != null;
        if (RuleLog.Due("GamePost.IsHere", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GamePost.IsHere", RuleLog.DetailSeconds, $"GamePost.IsHere: {about}, returns {here}");
        }

        return here;
    }

    public bool OwnerKnows(ZDOID about, long owner)
    {
        ZDOMan.ZDOPeer peer = PeerOf(owner);
        ZDO record = ZDOMan.instance.GetZDO(about);
        bool knows = peer != null && record != null &&
                     peer.m_zdos.TryGetValue(about, out ZDOMan.ZDOPeer.PeerZDOInfo info) &&
                     info.m_ownerRevision >= record.OwnerRevision;
        if (RuleLog.Due("GamePost.OwnerKnows", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GamePost.OwnerKnows", RuleLog.DetailSeconds,
                $"GamePost.OwnerKnows: {about}, owner here={peer != null}, returns {knows}");
        }

        return knows;
    }

    // with NET-01 on, this also ends the wait for his next turn
    public void TellOwner(ZDOID about, long owner)
    {
        ZDOMan.ZDOPeer peer = PeerOf(owner);
        peer?.ForceSendZDO(about);
        if (RuleLog.Due("GamePost.TellOwner", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GamePost.TellOwner", RuleLog.DetailSeconds,
                $"GamePost.TellOwner: {about}, owner here={peer != null}");
        }
    }

    // the same rule and order as in the game's round every two seconds: the server first, then the players as they came
    public void FindOwner(ZDOID about)
    {
        ZDO record = ZDOMan.instance.GetZDO(about);
        long owner = 0L;
        if (record != null && record.Persistent)
        {
            Vector3 place = record.GetPosition();
            owner = ZNetScene.InActiveArea(place, ZNet.instance.GetReferencePosition())
                ? Self
                : Peers(ZDOMan.instance).Where(peer => ZNetScene.InActiveArea(place, peer.m_peer.m_refPos))
                    .Select(peer => peer.m_peer.m_uid).FirstOrDefault();
        }

        if (owner != 0L)
        {
            record.SetOwner(owner);
        }

        if (RuleLog.Due("GamePost.FindOwner", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GamePost.FindOwner", RuleLog.DetailSeconds, $"GamePost.FindOwner: {about}, now {owner}");
        }
    }

    public void Apply(Letter<ZRoutedRpc.RoutedRPCData, ZDOID> letter)
    {
        ZNetView view = ZNetScene.instance.FindInstance(ZDOMan.instance.GetZDO(letter.About));
        letter.Content.m_parameters.SetPos(0);
        view.HandleRoutedRPC(letter.Content);
        NetworkingFeature.Delivery.Counter.Count(true);
        ModLog.Verbose($"GamePost.Apply: message {letter.Id} for {view.name}, after its wait");
    }

    public void Send(Letter<ZRoutedRpc.RoutedRPCData, ZDOID> letter, long target)
    {
        letter.Content.m_targetPeerID = target;
        letter.Content.m_parameters.SetPos(0);
        Route(ZRoutedRpc.instance, letter.Content);
        NetworkingFeature.Delivery.Counter.Count(true);
        ModLog.Verbose($"GamePost.Send: message {letter.Id} about {letter.About} to {target}");
    }

    public void GiveUp(Letter<ZRoutedRpc.RoutedRPCData, ZDOID> letter)
    {
        bool item = OwnerMessages.CarriesItem(letter.Patience) && LostItems.Return(letter.Content);
        NetworkingFeature.Delivery.Counter.Count(false);
        ModLog.Verbose($"GamePost.GiveUp: message {letter.Id} about {letter.About} found nobody in " +
                       $"{letter.Patience:0}s, item given back={item}");
    }

    internal static ZDOMan.ZDOPeer PeerOf(long player)
    {
        ZDOMan.ZDOPeer peer = Peers(ZDOMan.instance).FirstOrDefault(one => one.m_peer.m_uid == player);
        if (RuleLog.Due("GamePost.PeerOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GamePost.PeerOf", RuleLog.DetailSeconds, $"GamePost.PeerOf: found={peer != null}");
        }

        return peer;
    }
}
