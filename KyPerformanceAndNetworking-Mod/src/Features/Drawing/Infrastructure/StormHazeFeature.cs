// StormHazeFeature.cs - A storm draws fewer clouds of haze, each a little denser (REN-34).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>A storm draws fewer clouds of haze, each a little denser (REN-34).</summary>
internal sealed class StormHazeFeature : IFeature
{
    internal const string FeatureId = "storm-haze";
    private readonly FeatureGroup _group;

    internal StormHazeFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.ThinStormHaze, DrawingFeature.ThinHaze);
        ModLog.Verbose($"StormHazeFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("StormHazeFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("StormHazeFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("StormHazeFeature.Stop", _group.Stop());
    }
}
