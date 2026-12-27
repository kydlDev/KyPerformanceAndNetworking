// LoadingFeature.cs - Land and objects appear and disappear without freezes (STR-02, 03, 05, 07, 08).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Land and objects appear and disappear without freezes (STR-02, 03, 05, 07, 08).</summary>
internal sealed class LoadingFeature : IFeature
{
    internal const string FeatureId = "loading";
    private const string LoginWaits = "the game stands still for several seconds when a world begins";
    private const string GroundWaits = "the game can stand still while it waits for new ground";
    private readonly FeatureGroup _group;

    internal LoadingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmootherAreaLoading, Look, Creation, Removal,
            Arriving, Dungeons, WorldMap,
            Borders, Lookup, Zones, Ground, Growing, Shapes, FarLand, Edits, Power);
        Talk.Offer(Arrival.Ability, () => LifecycleRules.IsAttached(Arriving.State), Arrival.Take);
        ModLog.Verbose($"LoadingFeature: made, id={Id}");
    }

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
            FeatureBook.Ticked += ArrivalDesk.Round;
        }, () =>
        {
            Changes.ZoneChanges -= Arrival.Moved;
            FeatureBook.Ticked -= ArrivalDesk.Round;
        }),
        new HarmonyPatchPart("STR-17", typeof(TeleportEndPatch), "every portal takes at least eight seconds",
            "Player.UpdateTeleport"),
        new HarmonyPatchPart("STR-17", typeof(SpawnWaitPatch), "every login takes at least eight seconds longer",
            "Game.FindSpawnPoint"),
        new HarmonyPatchPart("STR-17", typeof(AreaReadyPatch), "a loading screen can wait for ever",
            "ZNetScene.IsAreaReady"));

    /// <summary>STR-14: the rooms of a dungeon over several frames.</summary>
    internal static FeatureUnit Dungeons { get; } = FeatureUnits.Make("STR-14", RoomsByTime.Finish,
        new ListenerPart("RoomsByTime", () => FeatureBook.Ticked += RoomsByTime.Round,
            () => FeatureBook.Ticked -= RoomsByTime.Round),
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

    /// <summary>STR-02, first part: a time limit instead of a fixed number of objects.</summary>
    internal static FeatureUnit Creation { get; } = FeatureUnits.Make("STR-02", CreationPacePatch.Forget,
        new HarmonyPatchPart("STR-02", typeof(CreationPacePatch), "objects appear at the game's pace",
            "ZNetScene.CreateObjectsSorted"));

    /// <summary>STR-03: removing objects over several frames.</summary>
    internal static FeatureUnit Removal { get; } = FeatureUnits.Make("STR-03", ObjectRemoval.Forget,
        new HarmonyPatchPart("STR-03", typeof(ObjectRemovalPatch), "leaving a large base can freeze for a moment",
            "ZNetScene.RemoveObjects"));

    /// <summary>STR-04: what never moves stays for a while; works inside STR-03.</summary>
    internal static FeatureUnit Borders { get; } = FeatureUnits.Make("STR-04", BorderKeep.Forget,
        new ListenerPart("BorderKeep", () => { }, () => { }));

    /// <summary>STR-08, first part: the ground the game waits for, and the thread that builds it.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("STR-08", () => { },
        new HarmonyPatchPart("STR-08", typeof(UrgentGroundPatch), GroundWaits, "HeightmapBuilder.RequestTerrainSync"),
        new HarmonyPatchPart("STR-08", typeof(GroundThreadPatch), GroundWaits, "HeightmapBuilder.BuildThread"),
        new HarmonyPatchPart("STR-08", typeof(GroundAskedPatch), GroundWaits, "HeightmapBuilder.RequestTerrain"),
        new HarmonyPatchPart("STR-08", typeof(GroundReadyPatch), GroundWaits, "HeightmapBuilder.IsTerrainReady"),
        new ListenerPart("GroundHelpers", GroundHelpers.Begin, GroundHelpers.End));

    /// <summary>STR-09 and STR-11: ground is built again when its heights changed, far pictures by time.</summary>
    internal static FeatureUnit Shapes { get; } = FeatureUnits.Make("STR-09", GroundShapes.Finish,
        new ListenerPart("GroundShapes", () => FeatureBook.Ticked += GroundShapes.Round,
            () => FeatureBook.Ticked -= GroundShapes.Round),
        new HarmonyPatchPart("STR-09", typeof(GroundShapePatch), "ground is built again when only its paint changed",
            "Heightmap.RebuildCollisionMesh"),
        new HarmonyPatchPart("STR-09", typeof(GroundPicturePatch), "changed ground is drawn anew in one frame",
            "Heightmap.RebuildRenderMesh"));

    /// <summary>STR-10: the far land; its picture is swapped by the patch of STR-09.</summary>
    internal static FeatureUnit FarLand { get; } = FeatureUnits.Make("STR-10", DistantGround.Forget,
        new HarmonyPatchPart("STR-10", typeof(FarLandPatch), "the far land is made in one frame every 256 m",
            "TerrainLod.RebuildAllHeightmaps"));

    /// <summary>STR-23: uploads to the graphics card behind a loading screen.</summary>
    internal static FeatureUnit Power { get; } = FeatureUnits.Make("STR-23", () =>
        {
            FullPower.Forget();
            BlackPicture.Forget();
        },
        new ListenerPart("FullPower", () =>
        {
            FeatureBook.Ticked += FullPower.Round;
            FeatureBook.Ticked += BlackPicture.Round;
        }, () =>
        {
            FeatureBook.Ticked -= FullPower.Round;
            FeatureBook.Ticked -= BlackPicture.Round;
        }));

    /// <summary>STR-12: two records with changes of the same ground.</summary>
    internal static FeatureUnit Edits { get; } = FeatureUnits.Make("STR-12", () => { },
        new HarmonyPatchPart("STR-12", typeof(DoubleGroundPatch), "the game may delete changes of the ground",
            "TerrainComp.TryCleanInvalidTCs"));

    /// <summary>SIM-16, first part: ripe fields grow up over many frames.</summary>
    internal static FeatureUnit Growing { get; } = FeatureUnits.Make("SIM-16", () => { },
        new HarmonyPatchPart("SIM-16", typeof(GrowthPacePatch), "coming back to a ripe field can stutter",
            "Plant.Grow"));

    /// <summary>STR-05: whether a zone that was left behind is still in use.</summary>
    internal static FeatureUnit Lookup { get; } = FeatureUnits.Make("STR-05", ZoneUse.Forget,
        new HarmonyPatchPart("STR-05", typeof(ZoneUsePatch), "zones that were left are checked the game's slow way",
            "ZNetScene.HaveInstanceInSector"));

    /// <summary>STR-07: the zones around the player, the nearest first.</summary>
    internal static FeatureUnit Zones { get; } = FeatureUnits.Make("STR-07", ZonesAround.Forget,
        new HarmonyPatchPart("STR-07", typeof(ZonesAroundPatch), "zones are made in the game's order",
            "ZoneSystem.CreateLocalZones"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LoadingFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LoadingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LoadingFeature.Stop", _group.Stop());
    }
}
