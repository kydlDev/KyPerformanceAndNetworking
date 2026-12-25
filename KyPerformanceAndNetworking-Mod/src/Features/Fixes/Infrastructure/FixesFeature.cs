// FixesFeature.cs - Repairs faults of the game that other features do not cover (FIX).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     Repairs faults of the game that other features do not cover (FIX; each unit below names its fault).
/// </summary>
internal sealed class FixesFeature : IFeature
{
    internal const string FeatureId = "fixes";
    private readonly FeatureGroup _group;

    internal FixesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.GameBugFixes, Health, Breeding, Night, Feasts,
            Floors, Water, Warmth, Tails, Growth, Effects, Zones, Sounds, Ice, Chests,
            Lines, Boats);
        ModLog.Verbose($"FixesFeature: made, id={Id}");
    }

    /// <summary>FIX-05: a creature with a broken health value can die again.</summary>
    internal static FeatureUnit Health { get; } = FeatureUnits.Make("FIX-05", () => { },
        new HarmonyPatchPart("FIX-05", typeof(BrokenHealthPatch), "a broken health value makes a creature immortal",
            "Character.SetHealth"));

    /// <summary>FIX-07: a creature that breeds but cannot be tamed.</summary>
    internal static FeatureUnit Breeding { get; } = FeatureUnits.Make("FIX-07", () => { },
        new HarmonyPatchPart("FIX-07", typeof(UntameableBreedingPatch), "some modded creatures write errors",
            "Procreation.Procreate"));

    /// <summary>FIX-13: the night passes as fast on a slow server.</summary>
    internal static FeatureUnit Night { get; } = FeatureUnits.Make("FIX-13", NightSkipPatch.Forget,
        new HarmonyPatchPart("FIX-13", typeof(NightSkipPatch), "sleeping takes longer on a slow server",
            "EnvMan.UpdateTimeSkip"));

    /// <summary>FIX-01: things stay on floors below the ground.</summary>
    internal static FeatureUnit Floors { get; } = FeatureUnits.Make("FIX-01", () => { },
        new HarmonyPatchPart("FIX-01", typeof(ItemOnFloorPatch), "things in cellars are lifted through the floor",
            "ItemDrop.TerrainCheck"),
        new HarmonyPatchPart("FIX-01", typeof(CartOnFloorPatch), "things in cellars are lifted through the floor",
            "Floating.TerrainCheck"),
        new HarmonyPatchPart("FIX-01", typeof(GraveOnFloorPatch), "tombstones in cellars are lifted through the floor",
            "TombStone.PositionCheck"));

    /// <summary>FIX-02: nobody stays wet from water that is gone.</summary>
    internal static FeatureUnit Water { get; } = FeatureUnits.Make("FIX-02", () => { },
        new HarmonyPatchPart("FIX-02", typeof(WaterOffPatch), "you can stay wet until you log out",
            "WaterVolume.OnDisable"));

    /// <summary>FIX-06, first part: warmth areas forget what is gone.</summary>
    internal static FeatureUnit Warmth { get; } = FeatureUnits.Make("FIX-06", () => { },
        new HarmonyPatchPart("FIX-06", typeof(WarmthAreaPatch), "fires still warm creatures that are gone",
            "EffectArea.CustomFixedUpdate"));

    /// <summary>FIX-26: long bodies move the same at any frame rate.</summary>
    internal static FeatureUnit Tails { get; } = FeatureUnits.Make("FIX-26", () => { },
        new HarmonyPatchPart("FIX-26", typeof(TailPatch), "serpents hang and stretch at low frame rates",
            "Tail.CustomLateUpdate"));

    /// <summary>FIX-08: one broken plant does not stop all others.</summary>
    internal static FeatureUnit Growth { get; } = FeatureUnits.Make("FIX-08", OneWarning.Forget,
        new HarmonyPatchPart("FIX-08", typeof(PlantLoopPatch), "one broken plant stops all others from growing",
            "Plant.SUpdate"),
        new HarmonyPatchPart("FIX-08", typeof(PlantFirstLookPatch), "a plant waits ten seconds for its first look",
            "Plant.Start"),
        new HarmonyPatchPart("FIX-08", typeof(SupportLoopPatch), "one broken rock stops all plants from growing",
            "StaticPhysics.SUpdate"));

    /// <summary>FIX-09, first part: a missing effect does not stop the action.</summary>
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

    /// <summary>FIX-17: who does not move keeps his facing.</summary>
    internal static FeatureUnit Ice { get; } = FeatureUnits.Make("FIX-17", () => { },
        new HarmonyPatchPart("FIX-17", typeof(IceFacingPatch), "standing on ice fills the log",
            "Character.UpdateWalking"),
        new HarmonyPatchPart("FIX-17", typeof(LookUpPatch), "looking straight up fills the log",
            "Character.SetLookDir"));

    /// <summary>FIX-23: every chest opens at its first row.</summary>
    internal static FeatureUnit Chests { get; } = FeatureUnits.Make("FIX-23", () => { },
        new HarmonyPatchPart("FIX-23", typeof(ChestViewPatch), "a chest opens where the last one was scrolled to",
            "InventoryGui.Show"));

    /// <summary>FIX-32: one timer for the line of a workbench extension.</summary>
    internal static FeatureUnit Lines { get; } = FeatureUnits.Make("FIX-32", StationLines.Forget,
        new HarmonyPatchPart("FIX-32", typeof(StationLinePatch), "looking at a workbench extension costs time",
            "StationExtension.StartConnectionEffect"));

    /// <summary>FIX-19: a boat takes no damage from a jump of the wave clock.</summary>
    internal static FeatureUnit Boats { get; } = FeatureUnits.Make("FIX-19", BoatImpactPatch.Forget,
        new HarmonyPatchPart("FIX-19", typeof(BoatImpactPatch), "boats take damage on calm water",
            "Ship.UpdateWaterForce"));

    /// <summary>FIX-20: a feast shows what is left of it.</summary>
    internal static FeatureUnit Feasts { get; } = FeatureUnits.Make("FIX-20", () => { },
        new HarmonyPatchPart("FIX-20", typeof(FeastPortionsPatch), "feasts show old portions to other players",
            "Feast.RPC_OnEat"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FixesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FixesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FixesFeature.Stop", _group.Stop());
    }
}
