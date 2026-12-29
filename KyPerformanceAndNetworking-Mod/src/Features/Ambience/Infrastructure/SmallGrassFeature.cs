// SmallGrassFeature.cs - Lists of grass begin small (C09). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>Lists of grass begin small (C09). Off by default.</summary>
internal sealed class SmallGrassFeature : IFeature
{
    internal const string FeatureId = "small-grass";
    private readonly FeatureGroup _group;

    internal SmallGrassFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmallGrassLists, Lists);
        ModLog.Verbose($"SmallGrassFeature: made, id={Id}");
    }

    /// <summary>C09: has a switch of its own.</summary>
    internal static FeatureUnit Lists { get; } = FeatureUnits.Make("C09-grass", GrassLists.GrowAll,
        new HarmonyPatchPart("C09-grass", typeof(GrassListPatch), "each list of grass takes 64 KB",
            "InstanceRenderer..ctor"),
        new HarmonyPatchPart("C09-grass", typeof(GrassAddPatch), "each list of grass takes 64 KB",
            "InstanceRenderer.AddInstance"),
        new HarmonyPatchPart("C09-grass", typeof(GrassSetPatch), "each list of grass takes 64 KB",
            "InstanceRenderer.Resize"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SmallGrassFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SmallGrassFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SmallGrassFeature.Stop", _group.Stop());
    }
}
