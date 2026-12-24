// NetworkingFeature.cs - What is sent to whom, how fast, and who takes care of what (NET, OWN).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>What is sent to whom, how fast, and who takes care of what (NET, OWN).</summary>
internal sealed class NetworkingFeature : IFeature
{
    internal const string FeatureId = "networking";
    private readonly FeatureGroup _group;

    internal NetworkingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmootherMultiplayer, Sending, List, Order, Window,
            Upload, Delivery, Hits, Stations, Joining, Broadcast, Ownership, Passengers);
        ModLog.Verbose($"NetworkingFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>NET-01 and NET-02: a due time per player, and his live position.</summary>
    internal static FeatureUnit Sending { get; } = FeatureUnits.Make("NET-01", SendTurns.Forget,
        new HarmonyPatchPart("NET-01", typeof(SendTurnsPatch), "players are sent data the game's way",
            "ZDOMan.SendZDOToPeers2"),
        new ListenerPart("NewOwner", () => Changes.OwnerChanges += SendTurns.OwnerChanged,
            () => Changes.OwnerChanges -= SendTurns.OwnerChanged),
        new HarmonyPatchPart("NET-01", typeof(ForcedRecordPatch), "an opened chest is told at the next turn",
            "ZDOPeer.ForceSendZDO"));

    /// <summary>NET-06: only what changed is looked at.</summary>
    internal static FeatureUnit List { get; } = FeatureUnits.Make("NET-06", SendList.Forget,
        new ListenerPart("ChangedZones", () => { }, () => { }),
        new HarmonyPatchPart("NET-06", typeof(SendListPatch), "the server goes through every record for every player",
            "ZDOMan.CreateSyncList"),
        new HarmonyPatchPart("NET-06", typeof(RecordsAroundPatch), "the server goes through every record for every " +
            "player", "ZDOMan.FindSectorObjects"));

    /// <summary>NET-05: what is sent to a player first.</summary>
    internal static FeatureUnit Order { get; } = FeatureUnits.Make("NET-05", RecordOrder.Forget,
        new HarmonyPatchPart("NET-05", typeof(RecordOrderPatch), "a busy place holds back everything far away",
            "ZDOMan.ServerSortSendZDOS"));

    /// <summary>NET-03: how much may be on its way to a player.</summary>
    internal static FeatureUnit Window { get; } = FeatureUnits.Make("NET-03", SendWindow.Forget,
        new HarmonyPatchPart("NET-03", typeof(SendWindowPatch), "distant players get data as slowly as in the game",
            "ZSteamSocket.GetSendQueueSize"));

    /// <summary>NET-04: the upload, shared by need, and the speed of every line.</summary>
    internal static FeatureUnit Upload { get; } = FeatureUnits.Make("NET-04", UploadRates.Forget,
        new HarmonyPatchPart("NET-04", typeof(UploadRatesPatch), "a player never gets more than 150 KB per second",
            "ZDOMan.UpdateStats"));

    /// <summary>OWN-06: a message for the owner of an object always reaches him.</summary>
    internal static FeatureUnit Delivery { get; } = FeatureUnits.Make("OWN-06",
        Infrastructure.Delivery.Forget,
        new HarmonyPatchPart("OWN-06", typeof(MessageLeavesPatch), "hits and items can get lost", "ZNetView.InvokeRPC"),
        new HarmonyPatchPart("OWN-06", typeof(MessagePassesPatch), "hits and items can get lost",
            "ZRoutedRpc.RPC_RoutedRPC"),
        new HarmonyPatchPart("OWN-06", typeof(MessageArrivesPatch), "hits and items can get lost",
            "ZRoutedRpc.HandleRoutedRPC"),
        new HarmonyPatchPart("OWN-06", typeof(MessageRoundPatch), "hits and items can get lost", "ZDOMan.Update"));

    /// <summary>OWN-06: a hit counts without its attacker.</summary>
    internal static FeatureUnit Hits { get; } = FeatureUnits.Make("OWN-06b", () => { },
        new HarmonyPatchPart("OWN-06b", typeof(UnknownAttackerPatch), "hits from far away can get lost",
            "Character.RPC_Damage"));

    /// <summary>OWN-07: a full station gives the item back.</summary>
    internal static FeatureUnit Stations { get; } = FeatureUnits.Make("OWN-07", () => { },
        new HarmonyPatchPart("OWN-07", typeof(FullFermenterPatch), "a full station can swallow an item",
            "Fermenter.RPC_AddItem"),
        new HarmonyPatchPart("OWN-07", typeof(FullOvenPatch), "a full station can swallow an item",
            "CookingStation.RPC_AddItem"),
        new HarmonyPatchPart("OWN-07", typeof(FullFirePatch), "a full station can swallow an item",
            "Fireplace.RPC_AddFuel"));

    /// <summary>NET-17: more time for players who are still loading.</summary>
    internal static FeatureUnit Joining { get; } = FeatureUnits.Make("NET-17", JoinGracePatch.Forget,
        new HarmonyPatchPart("NET-17", typeof(JoinGracePatch), "slow PCs can be thrown out while joining",
            "ZRpc.UpdatePing"));

    /// <summary>NET-14: messages about one object, only for players near it.</summary>
    internal static FeatureUnit Broadcast { get; } = FeatureUnits.Make("NET-14", Broadcasts.Forget,
        new HarmonyPatchPart("NET-14", typeof(BroadcastPatch), "every message goes to every player",
            "ZRoutedRpc.RouteRPC"));

    /// <summary>OWN-02, first part: who takes care of what, one player after the other.</summary>
    internal static FeatureUnit Ownership { get; } = FeatureUnits.Make("OWN-02", OwnershipPass.Forget,
        new HarmonyPatchPart("OWN-02", typeof(OwnershipPassPatch), "a server with many players stutters every 2 " +
            "seconds",
            "ZDOMan.ReleaseZDOS"));

    /// <summary>CHK-01: the speed of passengers on a ship.</summary>
    internal static FeatureUnit Passengers { get; } = FeatureUnits.Make("CHK-01", () => { },
        new HarmonyPatchPart("CHK-01", typeof(PassengerSpeedPatch), "passengers on ships move unevenly for others",
            "ZSyncTransform.OwnerSync"));
}
