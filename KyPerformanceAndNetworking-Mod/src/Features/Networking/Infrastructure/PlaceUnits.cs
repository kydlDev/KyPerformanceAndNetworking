// PlaceUnits.cs - Where players and things are for others.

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

/// <summary>Where players and things are for others.</summary>
internal static class PlaceUnits
{
    /// <summary>MOT-01: the own figure says when it was where it is; others may draw it evenly then.</summary>
    internal static FeatureUnit Stamps { get; } = FeatureUnits.Make("MOT-01", () => { },
        new ListenerPart("SendStamp", () => FeatureBook.Listen(SendStamp.Round),
            () => FeatureBook.Quit(SendStamp.Round)));

    /// <summary>MOT-08: the markers of other players on the map.</summary>
    internal static FeatureUnit Markers { get; } = FeatureUnits.Make("MOT-08", MapMarkers.Forget,
        new ListenerPart("MapMarkers", () => FeatureBook.Listen(MapMarkers.Round),
            () => FeatureBook.Quit(MapMarkers.Round)),
        new HarmonyPatchPart("MOT-08", typeof(MapMarkersPatch), "players on the map move in jerks",
            "Minimap.UpdatePlayerPins"));

    /// <summary>NET-12: places on a fast lane; has a switch of its own.</summary>
    internal static FeatureUnit Fast { get; } = FeatureUnits.Make("NET-12", FastLane.Forget,
        new ListenerPart("FastLane", () => FeatureBook.Listen(FastLane.Round),
            () => FeatureBook.Quit(FastLane.Round)));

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
}
