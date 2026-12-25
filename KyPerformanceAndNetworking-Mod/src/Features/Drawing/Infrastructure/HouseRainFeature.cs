// HouseRainFeature.cs - Less rain and snow is made while the player is in a house (REN-27).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Less rain and snow is made while the player is in a house (REN-27).</summary>
internal sealed class HouseRainFeature : IFeature
{
    internal const string FeatureId = "house-rain";
    private readonly FeatureGroup _group;

    internal HouseRainFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.LessRainInHouses, DrawingFeature.RainInHouses);
        ModLog.Verbose($"HouseRainFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("HouseRainFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("HouseRainFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("HouseRainFeature.Stop", _group.Stop());
    }
}
