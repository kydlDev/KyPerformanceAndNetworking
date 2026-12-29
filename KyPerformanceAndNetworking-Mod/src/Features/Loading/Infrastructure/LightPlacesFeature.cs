// LightPlacesFeature.cs - Villages, ruins and dungeons come with less work (STR-24 to 26). Off until proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Villages, ruins and dungeons come with less work (STR-24 to 26). Off until proven.</summary>
internal sealed class LightPlacesFeature : IFeature
{
    internal const string FeatureId = "light-places";
    private readonly FeatureGroup _group;

    internal LightPlacesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LightPlaces, PlaceModelUnits.Light,
            PlaceModelUnits.Ahead);
        ModLog.Verbose($"LightPlacesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LightPlacesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LightPlacesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LightPlacesFeature.Stop", _group.Stop());
    }
}
