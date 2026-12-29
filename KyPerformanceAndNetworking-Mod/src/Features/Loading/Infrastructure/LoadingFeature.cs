// LoadingFeature.cs - Land and objects appear and disappear without freezes (STR-02, 03, 05, 07, 08).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>Land and objects appear and disappear without freezes (STR-02, 03, 05, 07, 08).</summary>
internal sealed class LoadingFeature : IFeature
{
    internal const string FeatureId = "loading";
    private readonly FeatureGroup _group;

    internal LoadingFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.SmootherAreaLoading, ArrivalUnits.Look,
            ZoneUnits.Creation, ZoneUnits.Removal, ArrivalUnits.Arriving, ArrivalUnits.Dungeons, ArrivalUnits.WorldMap,
            ZoneUnits.Borders, ZoneUnits.Lookup, ZoneUnits.Zones, ZoneUnits.Ground, ZoneUnits.Growing,
            ZoneUnits.Shapes, ZoneUnits.FarLand, ZoneUnits.Edits, ArrivalUnits.Power);
        Talk.Offer(Arrival.Ability, () => LifecycleRules.IsAttached(ArrivalUnits.Arriving.State), Arrival.Take);
        ModLog.Verbose($"LoadingFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("LoadingFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("LoadingFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("LoadingFeature.Stop", _group.Stop());
    }
}
