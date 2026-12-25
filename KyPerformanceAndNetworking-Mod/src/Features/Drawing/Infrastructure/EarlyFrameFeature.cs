// EarlyFrameFeature.cs - The next frame starts while the last picture is still being drawn (REN-13).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The next frame starts while the last picture is still being drawn (REN-13).</summary>
internal sealed class EarlyFrameFeature : IFeature
{
    internal const string FeatureId = "early-frame";
    private readonly FeatureGroup _group;

    internal EarlyFrameFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.StartFramesEarly, DrawingFeature.Early);
        ModLog.Verbose($"EarlyFrameFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("EarlyFrameFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("EarlyFrameFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("EarlyFrameFeature.Stop", _group.Stop());
    }
}
