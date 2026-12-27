// NetworkingFeature.cs - What is sent to whom, how fast, and who takes care of what (NET, OWN).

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

/// <summary>What is sent to whom, how fast, and who takes care of what (NET, OWN).</summary>
internal sealed class NetworkingFeature : IFeature
{
    internal const string FeatureId = "networking";
    private readonly FeatureGroup _group;

    internal NetworkingFeature()
    {
        Agreements.EnterWorld = Talk.Begin;
        Talk.Offer(ServerEdits.Ability, () => LifecycleRules.IsAttached(Edits.State), ServerEdits.Take);
        Talk.Offer(PackedRecords.Ability, () => LifecycleRules.IsAttached(Packed.State), PackedRecords.Take);
        Talk.Offer(ChangedRecords.Ability, () => LifecycleRules.IsAttached(Changed.State), ChangedRecords.Take);
        Talk.AlwaysTake(PackedRecords.Ability);
        Talk.AlwaysTake(ChangedRecords.Ability);
        Talk.Offer(MapMarkers.Ability, () => LifecycleRules.IsAttached(Markers.State), MapMarkers.Take);
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmootherMultiplayer, Agreements, Sending, List,
            OwnChanges, Order, Window, Upload, Encoding, Movers, Fires, Ground, Delivery, Hits, Stations,
            Joining, Broadcast, Ownership, Leaving, Passengers,
            Edits, OldNews, Clock, Doors, Leave, Belongings, Pickup, Markers, Packed, Changed,
            Stamps, Crossplay, Leavers, Place, OpenOnes, Blocks, Insides, Kinds, SteamJoins);
        ModLog.Verbose($"NetworkingFeature: made, id={Id}");
    }

    /// <summary>NET-22: what both sides of a connection can do.</summary>
    internal static FeatureUnit Agreements { get; } = FeatureUnits.Make("NET-22", Talk.Forget,
        new HarmonyPatchPart("NET-22", typeof(PeerJoinsPatch), "what needs the mod on both sides stays off",
            "ZRoutedRpc.AddPeer"),
        new HarmonyPatchPart("NET-22", typeof(PeerLeavesPatch), "what needs the mod on both sides stays off",
            "ZRoutedRpc.RemovePeer"),
        new ListenerPart("SecondLook", () => FeatureBook.Ticked += Talk.Round, () => FeatureBook.Ticked -= Talk.Round));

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

    /// <summary>NET-08: a record is turned into bytes once for all players.</summary>
    internal static FeatureUnit Encoding { get; } = FeatureUnits.Make("NET-08", EncodeOnce.Forget,
        new HarmonyPatchPart("NET-08", typeof(EncodeOncePatch), "the server writes every record again for every player",
            "ZDO.Serialize"));

    /// <summary>NET-07: what only trembles or floats is told less often.</summary>
    internal static FeatureUnit Movers { get; } = FeatureUnits.Make("NET-07", QuietMovers.Forget,
        new HarmonyPatchPart("NET-07", typeof(QuietMoverPatch), "every trembling is sent", "ZSyncTransform." +
            "CustomLateUpdate"),
        new HarmonyPatchPart("NET-07", typeof(SpeedNoisePatch), "every trembling is sent", "Character.SyncVelocity"));

    /// <summary>NET-07: fires store their fuel less often.</summary>
    internal static FeatureUnit Fires { get; } = FeatureUnits.Make("NET-07b", SlowFires.Forget,
        new HarmonyPatchPart("NET-07b", typeof(SlowFirePatch), "every fire is sent every two seconds",
            "Fireplace.UpdateFireplace"));

    /// <summary>NET-07: changed ground is stored once per frame.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("NET-07c", GroundSaves.Forget,
        new HarmonyPatchPart("NET-07c", typeof(GroundSavePatch), "ground is stored for every single change",
            "TerrainComp.Save"),
        new HarmonyPatchPart("NET-07c", typeof(GroundFlushPatch), "ground is stored for every single change",
            "TerrainComp.Update"));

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

    /// <summary>NET-23: what the server changes on somebody else's object stays changed.</summary>
    internal static FeatureUnit Edits { get; } = FeatureUnits.Make("NET-23", ServerEdits.Forget,
        new ListenerPart("Rounds", () => FeatureBook.Ticked += ServerEdits.Round,
            () => FeatureBook.Ticked -= ServerEdits.Round),
        new HarmonyPatchPart("NET-23", typeof(PingSentPatch), "changes of the server can get lost", "ZRpc.Update"),
        new HarmonyPatchPart("NET-23", typeof(PingBackPatch), "changes of the server can get lost", "ZRpc.ReceivePing"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsFloatPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsVectorPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsRotationPatch), "changes of the server can get lost", "ZDO.Se" +
            "t"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsIntPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsLongPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsTextPatch), "changes of the server can get lost", "ZDO.Set"),
        new HarmonyPatchPart("NET-23", typeof(ServerSetsBytesPatch), "changes of the server can get lost", "ZDO.Set"));

    /// <summary>NET-21: the world's time.</summary>
    internal static FeatureUnit Clock { get; } = FeatureUnits.Make("NET-21", WorldClock.Forget,
        new ListenerPart("LostTime", () => FeatureBook.Ticked += WorldClock.AddLost,
            () => FeatureBook.Ticked -= WorldClock.AddLost),
        new HarmonyPatchPart("NET-21", typeof(ClockHeardPatch), "waves and ships can jump", "ZNet.RPC_NetTime"),
        new HarmonyPatchPart("NET-21", typeof(ClockStepPatch), "waves and ships can jump", "ZNet.UpdateNetTime"));

    /// <summary>NET-19: one join message per connection.</summary>
    internal static FeatureUnit Doors { get; } = FeatureUnits.Make("NET-19", () => { },
        new HarmonyPatchPart("NET-19", typeof(SecondJoinPatch), "a player can change his identity after joining",
            "ZNet.RPC_PeerInfo")
        {
            WorksBesideOthers = true
        });

    /// <summary>NET-16: the last data arrives before the connection is closed.</summary>
    internal static FeatureUnit Leave { get; } = FeatureUnits.Make("NET-16", () => { },
        new HarmonyPatchPart("NET-16", typeof(LastDataPatch), "the last things before a logout can get lost",
            "ZNet.StopAll"));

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

    /// <summary>NET-26: a player who leaves does not stop the server.</summary>
    internal static FeatureUnit Leavers { get; } = FeatureUnits.Make("NET-26", () => { },
        new HarmonyPatchPart("NET-26", typeof(ConnectionEndPatch), "the server stops for a moment when a player leaves",
            "ZSteamSocket.Close"));

    /// <summary>NET-15: a crossplay connection packs beside the game.</summary>
    internal static FeatureUnit Crossplay { get; } = FeatureUnits.Make("NET-15", () => { },
        new HarmonyPatchPart("NET-15", typeof(CrossplayPackingPatch), "crossplay connections can stop the game",
            "PlayFabZLibWorkQueue.Execute"),
        new ListenerPart("CrossplayPacking", CrossplayPacking.Begin, CrossplayPacking.End));

    /// <summary>MOT-01: the own figure says when it was where it is; others may draw it evenly then.</summary>
    internal static FeatureUnit Stamps { get; } = FeatureUnits.Make("MOT-01", () => { },
        new ListenerPart("SendStamp", () => FeatureBook.Ticked += SendStamp.Round,
            () => FeatureBook.Ticked -= SendStamp.Round));

    /// <summary>NET-09: only what changed in a record; works inside the patch of NET-10.</summary>
    internal static FeatureUnit Changed { get; } = FeatureUnits.Make("NET-09", ChangedRecords.Forget,
        new SaveFormatPart(),
        new ListenerPart("ChangedRecords", () => { }, () => { }));

    /// <summary>NET-10: records go packed.</summary>
    internal static FeatureUnit Packed { get; } = FeatureUnits.Make("NET-10", PackedRecords.Forget,
        new HarmonyPatchPart("NET-10", typeof(PackedRecordsPatch), "records are sent in their full size",
            "ZRpc.Invoke"));

    /// <summary>MOT-08: the markers of other players on the map.</summary>
    internal static FeatureUnit Markers { get; } = FeatureUnits.Make("MOT-08", MapMarkers.Forget,
        new ListenerPart("MapMarkers", () => FeatureBook.Ticked += MapMarkers.Round,
            () => FeatureBook.Ticked -= MapMarkers.Round),
        new HarmonyPatchPart("MOT-08", typeof(MapMarkersPatch), "players on the map move in jerks",
            "Minimap.UpdatePlayerPins"));

    /// <summary>NET-12: places on a fast lane; has a switch of its own.</summary>
    internal static FeatureUnit Fast { get; } = FeatureUnits.Make("NET-12", FastLane.Forget,
        new ListenerPart("FastLane", () => FeatureBook.Ticked += FastLane.Round,
            () => FeatureBook.Ticked -= FastLane.Round));

    /// <summary>CHK-01: the speed of passengers on a ship.</summary>
    internal static FeatureUnit Passengers { get; } = FeatureUnits.Make("CHK-01", () => { },
        new HarmonyPatchPart("CHK-01", typeof(PassengerSpeedPatch), "passengers on ships move unevenly for others",
            "ZSyncTransform.OwnerSync"));

    /// <summary>NET-29: after a portal the server hears at once where the player is.</summary>
    internal static FeatureUnit Place { get; } = FeatureUnits.Make("NET-29", PlaceReport.Forget,
        new HarmonyPatchPart("NET-29", typeof(PlaceReportPatch), "after a portal the server sends the old place for " +
                                                                 "up to two seconds", "ZNet.SendPeriodicData"));

    /// <summary>NET-31: open portals are compared by name.</summary>
    internal static FeatureUnit OpenOnes { get; } = FeatureUnits.Make("NET-31", OpenPortals.Begin,
        new HarmonyPatchPart("NET-31", typeof(PortalRoundPatch), "every open portal is compared with every other",
            "Game.ConnectPortals"),
        new HarmonyPatchPart("NET-31", typeof(PortalPartnerPatch), "every open portal is compared with every other",
            "Game.FindRandomUnconnectedPortal"));

    /// <summary>NET-30: the insides of dungeons wait until somebody comes near; works inside NET-06.</summary>
    internal static FeatureUnit Insides { get; } = FeatureUnits.Make("NET-30", QuietInsides.Forget,
        new ListenerPart("QuietInsides", () => FeatureBook.Ticked += QuietInsides.Round,
            () => FeatureBook.Ticked -= QuietInsides.Round));

    /// <summary>NET-37: all objects of one kind, for the mods of a server that ask for them again and again.</summary>
    internal static FeatureUnit Kinds { get; } = FeatureUnits.Make("NET-37", KindSearch.Forget,
        new ListenerPart("KindSearch", () =>
        {
            Changes.ZoneChanges += KindSearch.Heard;
            Changes.Received += KindSearch.Heard;
        }, () =>
        {
            Changes.ZoneChanges -= KindSearch.Heard;
            Changes.Received -= KindSearch.Heard;
        }),
        new HarmonyPatchPart("NET-37", typeof(RecordKindPatch), "a search for one kind goes through the whole world",
            "ZDO.SetPrefab"),
        new HarmonyPatchPart("NET-37", typeof(KindSearchPatch), "a search for one kind goes through the whole world",
            "ZDOMan.GetAllZDOsWithPrefabIterative"));

    /// <summary>NET-34: a known server is joined without asking whether it is a crossplay one.</summary>
    internal static FeatureUnit SteamJoins { get; } = FeatureUnits.Make("NET-34", SteamServers.Forget,
        new ListenerPart("SteamServers", () => FeatureBook.Ticked += SteamServers.Round,
            () => FeatureBook.Ticked -= SteamServers.Round),
        new HarmonyPatchPart("NET-34", typeof(CrossplayQuestionPatch), "every join first asks an online service",
            "ZPlayFabMatchmaking.FindHostByIp"));

    /// <summary>NET-32: blocks of bytes with the same content; works inside the patch of NET-23.</summary>
    internal static FeatureUnit Blocks { get; } = FeatureUnits.Make("NET-32", () => { },
        new ListenerPart("SameBytes", () => { }, () => { }));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("NetworkingFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("NetworkingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("NetworkingFeature.Stop", _group.Stop());
    }
}
