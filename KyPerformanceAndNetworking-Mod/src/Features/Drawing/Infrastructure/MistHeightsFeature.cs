// MistHeightsFeature.cs - The mist takes the heights of the ground from the map of the land (C08). Off until it is
// proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The mist takes the heights of the ground from the map of the land (C08). Off until it is proven.</summary>
internal sealed class MistHeightsFeature : IFeature
{
    internal const string FeatureId = "mist-heights";
    private readonly FeatureGroup _group;

    internal MistHeightsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.MistHeightsFromMap, Heights);
        ModLog.Verbose($"MistHeightsFeature: made, id={Id}");
    }

    /// <summary>C08: has a switch of its own.</summary>
    internal static FeatureUnit Heights { get; } = FeatureUnits.Make("C08", () => { },
        new HarmonyPatchPart("C08", typeof(MistHeightsPatch), "rays are sent to find the ground below the mist",
            "ParticleMist.FindMaxMistAlltitude"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MistHeightsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MistHeightsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MistHeightsFeature.Stop", _group.Stop());
    }
}
