// WorldPlacesFeature.cs - The first visit of a new world is shorter (STR-39). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>The first visit of a new world is shorter (STR-39). Off until it is proven.</summary>
internal sealed class WorldPlacesFeature : IFeature
{
    internal const string FeatureId = "world-places";
    private readonly FeatureGroup _group;

    internal WorldPlacesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FasterNewWorlds, PlaceModelUnits.World);
        ModLog.Verbose($"WorldPlacesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("WorldPlacesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("WorldPlacesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("WorldPlacesFeature.Stop", _group.Stop());
    }
}
