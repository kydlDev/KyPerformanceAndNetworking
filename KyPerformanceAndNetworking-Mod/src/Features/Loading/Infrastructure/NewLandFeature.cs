// NewLandFeature.cs - New land is made over several frames (STR-32). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>New land is made over several frames (STR-32). Off until it is proven.</summary>
internal sealed class NewLandFeature : IFeature
{
    internal const string FeatureId = "new-land";
    private readonly FeatureGroup _group;

    internal NewLandFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.NewLandInSteps, LandUnits.Plants);
        ModLog.Verbose($"NewLandFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("NewLandFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("NewLandFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("NewLandFeature.Stop", _group.Stop());
    }
}
