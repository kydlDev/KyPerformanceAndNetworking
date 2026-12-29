// SeedForestFeature.cs - Trees of land that nobody has visited are seen from afar (REN-18b). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>Trees of land that nobody has visited are seen from afar (REN-18b). Off until it is proven.</summary>
internal sealed class SeedForestFeature : IFeature
{
    internal const string FeatureId = "seed-forest";
    private readonly FeatureGroup _group;

    internal SeedForestFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.TreesOfUnvisitedLand, Unvisited);
        ModLog.Verbose($"SeedForestFeature: made, id={Id}");
    }

    /// <summary>REN-18b: has a switch of its own.</summary>
    internal static FeatureUnit Unvisited { get; } = FeatureUnits.Make("REN-18b", () => { },
        new ListenerPart("SeedForest", () => SeedForest.Switch(true), () => SeedForest.Switch(false)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SeedForestFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SeedForestFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SeedForestFeature.Stop", _group.Stop());
    }
}
