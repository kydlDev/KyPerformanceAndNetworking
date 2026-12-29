// OwnerUnits.cs - Who takes care of what, and what is told to him.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>Who takes care of what, and what is told to him.</summary>
internal static class OwnerUnits
{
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

    /// <summary>OWN-02, first part: who takes care of what, one player after the other.</summary>
    internal static FeatureUnit Ownership { get; } = FeatureUnits.Make("OWN-02", OwnershipPass.Forget,
        new HarmonyPatchPart("OWN-02", typeof(OwnershipPassPatch), "a server with many players stutters every 2 " +
                                                                   "seconds",
            "ZDOMan.ReleaseZDOS"));

    /// <summary>OWN-11: no freeze when a player leaves.</summary>
    internal static FeatureUnit Leaving { get; } = FeatureUnits.Make("OWN-11", LeftBehind.Forget,
        new ListenerPart("TemporaryRecords", () => Changes.Received += LeftBehind.Remember,
            () => Changes.Received -= LeftBehind.Remember),
        new HarmonyPatchPart("OWN-11", typeof(PlayerLeftPatch), "the server freezes for a moment when a player leaves",
            "ZDOMan.RemoveOrphanNonPersistentZDOS"));

    /// <summary>FIX-27: an old message does not take an object away from its new owner.</summary>
    internal static FeatureUnit OldNews { get; } = FeatureUnits.Make("FIX-27", RecordMeeting.Forget,
        new HarmonyPatchPart("FIX-27", typeof(RecordMeetingPatch), "a late message can give an object back to its " +
                                                                   "former owner", "ZDOMan.RPC_ZDOData"),
        new ListenerPart("LateRecords", () => Changes.Received += RecordMeeting.Arrived,
            () => Changes.Received -= RecordMeeting.Arrived));

    /// <summary>OWN-08: ship, following tame and bush belong to who uses them.</summary>
    internal static FeatureUnit Belongings { get; } = FeatureUnits.Make("OWN-08", () => { },
        new HarmonyPatchPart("OWN-08", typeof(HelmOwnerPatch), "a ship can answer its helmsman late",
            "ShipControlls.RPC_RequestControl"),
        new HarmonyPatchPart("OWN-08", typeof(TameOwnerPatch), "a tame can follow late", "Tameable.RPC_Command"));

    /// <summary>
    ///     OWN-08b: walking over items asks only for what fits. A feature of its own, because mods that change the
    ///     automatic pickup are common, and only this part has to make room for them.
    /// </summary>
    internal static FeatureUnit Pickup { get; } = FeatureUnits.Make("OWN-08b", () => { },
        new HarmonyPatchPart("OWN-08b", typeof(WalkingPickupPatch), "items are asked for that do not fit",
            "Player.AutoPickup"),
        new HarmonyPatchPart("OWN-08b", typeof(AskForItemPatch), "items are asked for that do not fit",
            "ItemDrop.RequestOwn"));
}
