// SendingUnits.cs - What is sent to a player, in which order and how fast.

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

/// <summary>What is sent to a player, in which order and how fast.</summary>
internal static class SendingUnits
{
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
        new HarmonyPatchPart("NET-06", typeof(ClientListPatch), "a PC sorts all of its changes for every packet",
            "ZDOMan.CreateSyncList"),
        new HarmonyPatchPart("NET-06", typeof(RecordsAroundPatch), "the server goes through every record for every " +
                                                                   "player", "ZDOMan.FindSectorObjects"));

    /// <summary>NET-41: the changes of a player's own PC; works inside a patch of NET-06.</summary>
    internal static FeatureUnit OwnChanges { get; } = FeatureUnits.Make("NET-41", ClientList.Forget,
        new HarmonyPatchPart("NET-41", typeof(ClientChangedPatch), "while a large base comes up this PC sorts all of " +
                                                                   "its changes for every packet",
            "ZDOMan.ClientChanged"));

    /// <summary>NET-05: what is sent to a player first.</summary>
    internal static FeatureUnit Order { get; } = FeatureUnits.Make("NET-05", SendKinds.Forget,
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

    /// <summary>NET-08: a record is turned into bytes once for all players.</summary>
    internal static FeatureUnit Encoding { get; } = FeatureUnits.Make("NET-08", EncodeOnce.Forget,
        new HarmonyPatchPart("NET-08", typeof(EncodeOncePatch), "the server writes every record again for every player",
            "ZDO.Serialize"));

    /// <summary>NET-10: records go packed.</summary>
    internal static FeatureUnit Packed { get; } = FeatureUnits.Make("NET-10", PackedRecords.Forget,
        new HarmonyPatchPart("NET-10", typeof(PackedRecordsPatch), "records are sent in their full size",
            "ZRpc.Invoke"));

    /// <summary>NET-09: only what changed in a record; works inside the patch of NET-10.</summary>
    internal static FeatureUnit Changed { get; } = FeatureUnits.Make("NET-09", ChangedRecords.Forget,
        new SaveFormatPart(),
        new ListenerPart("ChangedRecords", () => { }, () => { }));
}
