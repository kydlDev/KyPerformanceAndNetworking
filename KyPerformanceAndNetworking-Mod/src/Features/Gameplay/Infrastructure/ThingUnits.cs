// ThingUnits.cs - Changes of things on the ground and of how they look.

using System;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>Changes of things on the ground and of how they look.</summary>
internal static class ThingUnits
{
    /// <summary>SIM-19: equal items on the ground become one stack.</summary>
    internal static FeatureUnit Piles { get; } = FeatureUnits.Make("SIM-19", () => { },
        new HarmonyPatchPart("SIM-19", typeof(ItemPilesPatch), "equal items on the ground stay apart",
            "ItemDrop.SlowUpdate"));

    /// <summary>FIX-30: objects that are wrongly marked as visible from afar. Changes the saved world.</summary>
    internal static FeatureUnit Marks { get; } = FeatureUnits.Make("FIX-30", FarMarks.Forget,
        new ListenerPart("FarMarks", () => FeatureBook.Listen(FarMarks.Round),
            () => FeatureBook.Quit(FarMarks.Round)));

    /// <summary>OPT-06: less smoke in the open, less dust from building.</summary>
    internal static FeatureUnit Dust { get; } = FeatureUnits.Make("OPT-06", BuildingDust.Forget,
        new HarmonyPatchPart("OPT-06", typeof(SmokePatch), "all smoke is made", "SmokeSpawner.Spawn"));

    /// <summary>OPT-07: glowing plants give no light.</summary>
    internal static FeatureUnit Glow { get; } = FeatureUnits.Make("OPT-07", PlantLights.Restore,
        new HarmonyPatchPart("OPT-07", typeof(PlantLightPatch), "glowing plants give light", "Pickable.Awake"),
        new HarmonyPatchPart("OPT-07", typeof(SaplingLightPatch), "glowing plants give light", "Plant.Awake"));

    /// <summary>OPT-08: few bees at a hive.</summary>
    internal static FeatureUnit Bees { get; } = FeatureUnits.Make("OPT-08", HiveBees.Restore,
        new HarmonyPatchPart("OPT-08", typeof(BeehivePatch), "all bees are shown", "Beehive.Awake"));

    /// <summary>OPT-09: ground higher or deeper than 8 m stays.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("OPT-09", HighGround.Forget,
        new HarmonyPatchPart("OPT-09", typeof(GroundHeightPatch), "ground beyond 8 m is cut off", "TerrainComp.ApplyT" +
            "oHeightmap")
        {
            WorksBesideOthers = true
        },
        new HarmonyPatchPart("OPT-09", typeof(GroundLevelPatch), "ground beyond 8 m is cut off", "TerrainComp.LevelTe" +
            "rrain")
        {
            WorksBesideOthers = true
        },
        new HarmonyPatchPart("OPT-09", typeof(GroundRaisePatch), "ground beyond 8 m is cut off", "TerrainComp.RaiseTe" +
            "rrain")
        {
            WorksBesideOthers = true
        },
        new ListenerPart("HighGround", () => FeatureBook.Listen(HighGround.Round),
            () => FeatureBook.Quit(HighGround.Round)));
}
