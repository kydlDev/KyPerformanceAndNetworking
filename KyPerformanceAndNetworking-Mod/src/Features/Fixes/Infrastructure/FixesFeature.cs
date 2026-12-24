// FixesFeature.cs - Repairs faults of the game that other features do not cover (FIX-05, 07, 13, 20).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>Repairs faults of the game that other features do not cover (FIX-05, 07, 13, 20).</summary>
internal sealed class FixesFeature : IFeature
{
    internal const string FeatureId = "fixes";
    private readonly FeatureGroup _group;

    internal FixesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.GameBugFixes, Health, Breeding, Night, Feasts);
        ModLog.Verbose($"FixesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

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

    /// <summary>FIX-20: a feast shows what is left of it.</summary>
    internal static FeatureUnit Feasts { get; } = FeatureUnits.Make("FIX-20", () => { },
        new HarmonyPatchPart("FIX-20", typeof(FeastPortionsPatch), "feasts show old portions to other players",
            "Feast.RPC_OnEat"));
}
