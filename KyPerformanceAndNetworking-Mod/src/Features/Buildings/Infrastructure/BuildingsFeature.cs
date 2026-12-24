// BuildingsFeature.cs - Checks building pieces with less work and evenly spread (SIM-01, SIM-02, SIM-04).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>Checks building pieces with less work and evenly spread (SIM-01, SIM-02, SIM-04).</summary>
internal sealed class BuildingsFeature : IFeature
{
    internal const string FeatureId = "buildings";
    private readonly FeatureGroup _group;

    internal BuildingsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterBuildingChecks, Support, Round, Appearance);
        ModLog.Verbose($"BuildingsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>SIM-01, first part: a piece on unchanged ground needs no new support check.</summary>
    internal static FeatureUnit Support { get; } = FeatureUnits.Make("SIM-01", GroundSupport.Forget,
        new HarmonyPatchPart("SIM-01", typeof(GroundSupportPatch), "support is checked the game's way",
            "WearNTear.UpdateSupport"),
        new HarmonyPatchPart("SIM-01", typeof(GroundChangedPatch), "support is checked the game's way",
            "Heightmap.Regenerate"));

    /// <summary>SIM-02: the checks of all pieces, spread over a second.</summary>
    internal static FeatureUnit Round { get; } = FeatureUnits.Make("SIM-02", WearSpread.Forget,
        new HarmonyPatchPart("SIM-02", typeof(WearSpreadPatch), "pieces are checked at the game's pace",
            "WearNTearUpdater.UpdateWearNTear"));

    /// <summary>SIM-04: a look is only set when it changed.</summary>
    internal static FeatureUnit Appearance { get; } = FeatureUnits.Make("SIM-04", PieceAppearancePatch.Forget,
        new HarmonyPatchPart("SIM-04", typeof(PieceAppearancePatch), "looks are set again on every check",
            "WearNTear.UpdateVisual"));
}
