// KeepFrameRateFeature.cs - Takes a little of the far picture away while the frame rate is too low (FND-10). Off.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Takes a little of the far picture away while the frame rate is too low (FND-10). Off.</summary>
internal sealed class KeepFrameRateFeature : IFeature
{
    internal const string FeatureId = "keep-frame-rate";
    private readonly FeatureGroup _group;

    internal KeepFrameRateFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.KeepsFrameRate, DrawingFeature.Keeping);
        ModLog.Verbose($"KeepFrameRateFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("KeepFrameRateFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("KeepFrameRateFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("KeepFrameRateFeature.Stop", _group.Stop());
    }
}
