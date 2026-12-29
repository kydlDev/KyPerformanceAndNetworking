// ArrivalUnits.cs - Loading screens, dungeons and the map of the world.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Loading screens, dungeons and the map of the world.</summary>
internal static class ArrivalUnits
{
    private const string LoginWaits = "the game stands still for several seconds when a world begins";

    /// <summary>STR-01: nothing is looked at while nothing changed.</summary>
    internal static FeatureUnit Look { get; } = FeatureUnits.Make("STR-01", SceneLook.Forget,
        new ListenerPart("ZoneChanges", () => Changes.ZoneChanges += SceneLook.Moved,
            () => Changes.ZoneChanges -= SceneLook.Moved),
        new HarmonyPatchPart("STR-01", typeof(SceneLookPatch), "every object is looked at thirty times a second",
            "ZNetScene.CreateDestroyObjects"));

    /// <summary>STR-17 to STR-19: a loading screen ends when the place is ready.</summary>
    internal static FeatureUnit Arriving { get; } = FeatureUnits.Make("STR-17", Arrival.Forget,
        new ListenerPart("Arrival", () =>
        {
            Changes.ZoneChanges += Arrival.Moved;
            FeatureBook.Listen(ArrivalDesk.Round);
        }, () =>
        {
            Changes.ZoneChanges -= Arrival.Moved;
            FeatureBook.Quit(ArrivalDesk.Round);
        }),
        new HarmonyPatchPart("STR-17", typeof(TeleportEndPatch), "every portal takes at least eight seconds",
            "Player.UpdateTeleport"),
        new HarmonyPatchPart("STR-17", typeof(SpawnWaitPatch), "every login takes at least eight seconds longer",
            "Game.FindSpawnPoint"),
        new HarmonyPatchPart("STR-17", typeof(AreaReadyPatch), "a loading screen can wait for ever",
            "ZNetScene.IsAreaReady"));

    /// <summary>STR-14: the rooms of a dungeon over several frames.</summary>
    internal static FeatureUnit Dungeons { get; } = FeatureUnits.Make("STR-14", RoomsByTime.Finish,
        new ListenerPart("RoomsByTime", () => FeatureBook.Listen(RoomsByTime.Round),
            () => FeatureBook.Quit(RoomsByTime.Round)),
        new HarmonyPatchPart("STR-14", typeof(DungeonRoomsPatch), "a dungeon is put together in one frame",
            "DungeonGenerator.Spawn"),
        new HarmonyPatchPart("STR-14", typeof(DungeonModelsPatch), "a dungeon is put together in one frame",
            "DungeonGenerator.ReleaseHeldReferences"),
        new HarmonyPatchPart("STR-14", typeof(DungeonLeavesPatch), "a dungeon is put together in one frame",
            "DungeonGenerator.OnDestroy"));

    /// <summary>STR-20: lakes, rivers, streams and the picture of the world map on several cores.</summary>
    internal static FeatureUnit WorldMap { get; } = FeatureUnits.Make("STR-20", RiverSearch.Forget,
        new HarmonyPatchPart("STR-20", typeof(LakesPatch), LoginWaits, "WorldGenerator.MergePoints"),
        new HarmonyPatchPart("STR-20", typeof(RiverEndsPatch), LoginWaits, "WorldGenerator.FindRandomRiverEnd"),
        new HarmonyPatchPart("STR-20", typeof(RiverAllowedPatch), LoginWaits, "WorldGenerator.IsRiverAllowed"),
        new HarmonyPatchPart("STR-20", typeof(StreamStartPatch), LoginWaits, "WorldGenerator.FindStreamStartPoint"),
        new HarmonyPatchPart("STR-20", typeof(StreamEndPatch), LoginWaits, "WorldGenerator.FindStreamEndPoint"),
        new HarmonyPatchPart("STR-20", typeof(WorldMapPatch), "the first map of a world takes several seconds",
            "Minimap.GenerateWorldMap"));

    /// <summary>STR-23: uploads to the graphics card behind a loading screen.</summary>
    internal static FeatureUnit Power { get; } = FeatureUnits.Make("STR-23", () =>
        {
            FullPower.Forget();
            BlackPicture.Forget();
        },
        new ListenerPart("FullPower", () =>
        {
            FeatureBook.Listen(FullPower.Round);
            FeatureBook.Listen(BlackPicture.Round);
        }, () =>
        {
            FeatureBook.Quit(FullPower.Round);
            FeatureBook.Quit(BlackPicture.Round);
        }));
}
