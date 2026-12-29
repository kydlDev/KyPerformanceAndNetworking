// ZoneUnits.cs - Objects and ground that come and go around the player.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Objects and ground that come and go around the player.</summary>
internal static class ZoneUnits
{
    private const string GroundWaits = "the game can stand still while it waits for new ground";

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
        new ListenerPart("GroundShapes", () => FeatureBook.Listen(GroundShapes.Round),
            () => FeatureBook.Quit(GroundShapes.Round)),
        new HarmonyPatchPart("STR-09", typeof(GroundShapePatch), "ground is built again when only its paint changed",
            "Heightmap.RebuildCollisionMesh"),
        new HarmonyPatchPart("STR-09", typeof(GroundPicturePatch), "changed ground is drawn anew in one frame",
            "Heightmap.RebuildRenderMesh"));

    /// <summary>STR-10: the far land; its picture is swapped by the patch of STR-09.</summary>
    internal static FeatureUnit FarLand { get; } = FeatureUnits.Make("STR-10", DistantGround.Forget,
        new HarmonyPatchPart("STR-10", typeof(FarLandPatch), "the far land is made in one frame every 256 m",
            "TerrainLod.RebuildAllHeightmaps"));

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
}
