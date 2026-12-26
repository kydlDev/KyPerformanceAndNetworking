// HouseHazeFeature.cs - The haze of a storm stays out of houses (REN-29).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>The haze of a storm stays out of houses (REN-29).</summary>
internal sealed class HouseHazeFeature : IFeature
{
    internal const string FeatureId = "house-haze";
    private readonly FeatureGroup _group;

    internal HouseHazeFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.LessHazeInHouses, DrawingFeature.HazeInHouses);
        ModLog.Verbose($"HouseHazeFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("HouseHazeFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("HouseHazeFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("HouseHazeFeature.Stop", _group.Stop());
    }
}
