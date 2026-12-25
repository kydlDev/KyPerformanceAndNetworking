// DryHousesFeature.cs - No snow, rain or ash is drawn under roofs and upper floors (REN-28).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>No snow, rain or ash is drawn under roofs and upper floors (REN-28).</summary>
internal sealed class DryHousesFeature : IFeature
{
    internal const string FeatureId = "dry-houses";
    private readonly FeatureGroup _group;

    internal DryHousesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.NoWeatherUnderRoofs, DrawingFeature.DryRooms);
        ModLog.Verbose($"DryHousesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("DryHousesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("DryHousesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("DryHousesFeature.Stop", _group.Stop());
    }
}
