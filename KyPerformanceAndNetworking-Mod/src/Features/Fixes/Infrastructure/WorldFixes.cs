// WorldFixes.cs - Mistakes of the game with things and places.

using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>Mistakes of the game with things and places.</summary>
internal static class WorldFixes
{
    /// <summary>FIX-01: things stay on floors below the ground.</summary>
    internal static FeatureUnit Floors { get; } = FeatureUnits.Make("FIX-01", () => { },
        new HarmonyPatchPart("FIX-01", typeof(ItemOnFloorPatch), "things in cellars are lifted through the floor",
            "ItemDrop.TerrainCheck"),
        new HarmonyPatchPart("FIX-01", typeof(CartOnFloorPatch), "things in cellars are lifted through the floor",
            "Floating.TerrainCheck"),
        new HarmonyPatchPart("FIX-01", typeof(GraveOnFloorPatch), "tombstones in cellars are lifted through the floor",
            "TombStone.PositionCheck"));

    /// <summary>FIX-08: one broken plant does not stop all others.</summary>
    internal static FeatureUnit Growth { get; } = FeatureUnits.Make("FIX-08", OneWarning.Forget,
        new HarmonyPatchPart("FIX-08", typeof(PlantLoopPatch), "one broken plant stops all others from growing",
            "Plant.SUpdate"),
        new HarmonyPatchPart("FIX-08", typeof(PlantFirstLookPatch), "a plant waits ten seconds for its first look",
            "Plant.Start"),
        new HarmonyPatchPart("FIX-08", typeof(SupportLoopPatch), "one broken rock stops all plants from growing",
            "StaticPhysics.SUpdate"));

    /// <summary>FIX-09: a missing effect, recipe, piece or creature does not stop the action.</summary>
    internal static FeatureUnit Effects { get; } = FeatureUnits.Make("FIX-09", OneWarning.Forget,
        new HarmonyPatchPart("FIX-09", typeof(MissingEffectPatch), "a missing effect of a mod stops the action",
            "EffectList.Create"));

    /// <summary>FIX-10: a new zone that fails is not placed twice.</summary>
    internal static FeatureUnit Zones { get; } = FeatureUnits.Make("FIX-10", HalfPlacedZone.Forget,
        new HarmonyPatchPart("FIX-10", typeof(HalfPlacedZonePatch), "a new area that fails is placed twice",
            "ZoneSystem.SpawnZone"));

    /// <summary>FIX-14: a fire that is lit again is one sound.</summary>
    internal static FeatureUnit Sounds { get; } = FeatureUnits.Make("FIX-14", () => { },
        new HarmonyPatchPart("FIX-14", typeof(LoopingSoundPatch), "fires fall silent after they were lit again",
            "AudioMan.RegisterLoopingSound"));

    /// <summary>FIX-23: every chest opens at its first row.</summary>
    internal static FeatureUnit Chests { get; } = FeatureUnits.Make("FIX-23", () => { },
        new HarmonyPatchPart("FIX-23", typeof(ChestViewPatch), "a chest opens where the last one was scrolled to",
            "InventoryGui.Show"));

    /// <summary>FIX-33: a chest shows what is in it now, not a second ago.</summary>
    internal static FeatureUnit Contents { get; } = FeatureUnits.Make("FIX-33", () => { },
        new HarmonyPatchPart("FIX-33", typeof(ChestOpensPatch), "a chest can open with old content",
            "Container.SetInUse"),
        new HarmonyPatchPart("FIX-33", typeof(TakeAllPatch), "taking everything can take old content",
            "Container.RPC_TakeAllResponse"),
        new HarmonyPatchPart("FIX-33", typeof(StackAllPatch), "stacking can overwrite new content",
            "Container.RPC_StackResponse"));

    /// <summary>FIX-32: one timer for the line of a workbench extension.</summary>
    internal static FeatureUnit Lines { get; } = FeatureUnits.Make("FIX-32", StationLines.Forget,
        new HarmonyPatchPart("FIX-32", typeof(StationLinePatch), "looking at a workbench extension costs time",
            "StationExtension.StartConnectionEffect"));

    /// <summary>FIX-34: an object number that is there twice does not keep a world from loading.</summary>
    internal static FeatureUnit Doubles { get; } = FeatureUnits.Make("FIX-34", DoubleRecords.Forget,
        new HarmonyPatchPart("FIX-34", typeof(DoubleRecordsPatch), "a world with a double object does not open",
            "ZDOMan.Load"),
        new HarmonyPatchPart("FIX-34", typeof(DoubleChunkRecordsPatch), "a world with a double object does not open",
            "ZDOMan.LoadChunks"));

    /// <summary>SIM-12: room for links of the path map.</summary>
    internal static FeatureUnit PathRoom { get; } = FeatureUnits.Make("SIM-12", PathLinkRoom.Forget,
        new ListenerPart("PathLinkRoom", () => FeatureBook.Listen(PathLinkRoom.Round),
            () => FeatureBook.Quit(PathLinkRoom.Round)));

    /// <summary>FIX-18: a letter that a font does not have comes from another font of the game.</summary>
    internal static FeatureUnit Fonts { get; } = FeatureUnits.Make("FIX-18", SpareFonts.Forget,
        new ListenerPart("SpareFonts", () => RuleLog.Decision("SpareFonts", Fonts.State), SpareFonts.Forget));

    /// <summary>FIX-20: a feast shows what is left of it.</summary>
    internal static FeatureUnit Feasts { get; } = FeatureUnits.Make("FIX-20", () => { },
        new HarmonyPatchPart("FIX-20", typeof(FeastPortionsPatch), "feasts show old portions to other players",
            "Feast.RPC_OnEat"));
}
