// FogEdgeFeature.cs - What fog or a storm hides completely is not drawn (REN-37).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>What fog or a storm hides completely is not drawn (REN-37).</summary>
internal sealed class FogEdgeFeature : IFeature
{
    internal const string FeatureId = "fog-edge";
    private readonly FeatureGroup _group;

    internal FogEdgeFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.SkipBehindFog, DrawingFeature.BehindFog);
        ModLog.Verbose($"FogEdgeFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FogEdgeFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FogEdgeFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FogEdgeFeature.Stop", _group.Stop());
    }
}
