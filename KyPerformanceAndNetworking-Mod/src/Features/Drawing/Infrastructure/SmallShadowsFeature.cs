// SmallShadowsFeature.cs - Small things far away cast no shadow (REN-07). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Small things far away cast no shadow (REN-07). Off until its look is approved.</summary>
internal sealed class SmallShadowsFeature : IFeature
{
    internal const string FeatureId = "small-shadows";
    private readonly FeatureGroup _group;

    internal SmallShadowsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.NoSmallFarShadows, DrawingFeature.Small);
        ModLog.Verbose($"SmallShadowsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SmallShadowsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SmallShadowsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SmallShadowsFeature.Stop", _group.Stop());
    }
}
