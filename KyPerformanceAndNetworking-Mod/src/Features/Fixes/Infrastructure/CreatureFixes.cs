// CreatureFixes.cs - Mistakes of the game with creatures, players and boats.

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>Mistakes of the game with creatures, players and boats.</summary>
internal static class CreatureFixes
{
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

    /// <summary>FIX-02: nobody stays wet from water that is gone.</summary>
    internal static FeatureUnit Water { get; } = FeatureUnits.Make("FIX-02", () => { },
        new HarmonyPatchPart("FIX-02", typeof(WaterOffPatch), "you can stay wet until you log out",
            "WaterVolume.OnDisable"));

    /// <summary>FIX-06, first part: warmth areas forget what is gone, and empty ones are not asked.</summary>
    internal static FeatureUnit Warmth { get; } = WithStart(FeatureUnits.Make("FIX-06", WarmthAreas.End,
        new HarmonyPatchPart("FIX-06", typeof(WarmthAreaPatch), "fires still warm creatures that are gone",
            "EffectArea.CustomFixedUpdate"),
        new HarmonyPatchPart("FIX-06", typeof(WarmthAppearsPatch), "every fire is asked in every step",
            "EffectArea.OnEnable"),
        new HarmonyPatchPart("FIX-06", typeof(WarmthEnteredPatch), "every fire is asked in every step",
            "EffectArea.OnTriggerEnter")), WarmthAreas.Begin);

    /// <summary>FIX-26: long bodies move the same at any frame rate.</summary>
    internal static FeatureUnit Tails { get; } = FeatureUnits.Make("FIX-26", () => { },
        new HarmonyPatchPart("FIX-26", typeof(TailPatch), "serpents hang and stretch at low frame rates",
            "Tail.CustomLateUpdate"));

    /// <summary>FIX-17: who does not move keeps his facing.</summary>
    internal static FeatureUnit Ice { get; } = FeatureUnits.Make("FIX-17", () => { },
        new HarmonyPatchPart("FIX-17", typeof(IceFacingPatch), "standing on ice fills the log",
            "Character.UpdateWalking"),
        new HarmonyPatchPart("FIX-17", typeof(LookUpPatch), "looking straight up fills the log",
            "Character.SetLookDir"));

    /// <summary>FIX-19: a boat takes no damage from a jump of the wave clock.</summary>
    internal static FeatureUnit Boats { get; } = FeatureUnits.Make("FIX-19", BoatImpactPatch.Forget,
        new HarmonyPatchPart("FIX-19", typeof(BoatImpactPatch), "boats take damage on calm water",
            "Ship.UpdateWaterForce"));

    /// <summary>FIX-36: a sinking rock writes no error.</summary>
    internal static FeatureUnit Sinking { get; } = FeatureUnits.Make("FIX-36", () => { },
        new HarmonyPatchPart("FIX-36", typeof(LeviathanLeftPatch), "a sinking rock can write an error",
            "Leviathan.RPC_Left"));

    private static FeatureUnit WithStart(FeatureUnit unit, Action start)
    {
        unit.EnterWorld = start;
        ModLog.Verbose($"CreatureFixes.WithStart: {unit.Id}, {start.Method.Name}");
        return unit;
    }
}
