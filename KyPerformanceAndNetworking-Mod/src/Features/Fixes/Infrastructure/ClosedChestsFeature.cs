// ClosedChestsFeature.cs - Mods that use a closed chest get what is in it now (FIX-33b). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>Mods that use a closed chest get what is in it now (FIX-33b). Off by default.</summary>
internal sealed class ClosedChestsFeature : IFeature
{
    internal const string FeatureId = "closed-chests";
    private readonly FeatureGroup _group;

    internal ClosedChestsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FreshClosedChests, Closed);
        ModLog.Verbose($"ClosedChestsFeature: made, id={Id}");
    }

    /// <summary>FIX-33b: has a switch of its own.</summary>
    internal static FeatureUnit Closed { get; } = FeatureUnits.Make("FIX-33b", ClosedChests.Forget,
        new HarmonyPatchPart("FIX-33b", typeof(ChestContentAskedPatch), "a mod can get old content of a closed chest",
            "Container.GetInventory"),
        new HarmonyPatchPart("FIX-33b", typeof(ChestStoredPatch), "a mod can store a chest on old content",
            "Container.Save"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("ClosedChestsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("ClosedChestsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("ClosedChestsFeature.Stop", _group.Stop());
    }
}
