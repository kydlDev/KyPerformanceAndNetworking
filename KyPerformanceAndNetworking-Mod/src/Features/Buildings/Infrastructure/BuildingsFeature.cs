// BuildingsFeature.cs - Checks building pieces with less work and evenly spread (SIM-01 to SIM-05).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>Checks building pieces with less work and evenly spread (SIM-01 to SIM-05).</summary>
internal sealed class BuildingsFeature : IFeature
{
    internal const string FeatureId = "buildings";
    private readonly FeatureGroup _group;

    internal BuildingsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterBuildingChecks, SupportUnits.Added,
            SupportUnits.Support, SupportUnits.Hold, PieceUnits.Roofs, PieceUnits.Round, PieceUnits.Appearance,
            SupportUnits.Tenants, PieceUnits.Snow, SupportUnits.Border, SupportUnits.Settled, SupportUnits.Sleep,
            PieceUnits.Looks);
        ModLog.Verbose($"BuildingsFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("BuildingsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("BuildingsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("BuildingsFeature.Stop", _group.Stop());
    }
}
