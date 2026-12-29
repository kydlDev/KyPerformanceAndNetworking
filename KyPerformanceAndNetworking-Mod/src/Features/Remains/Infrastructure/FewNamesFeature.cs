// FewNamesFeature.cs - Only the nearest players have a name (CRW-06). Off until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Remains.Infrastructure;

/// <summary>Only the nearest players have a name (CRW-06). Off until it is proven.</summary>
internal sealed class FewNamesFeature : IFeature
{
    internal const string FeatureId = "few-names";
    private readonly FeatureGroup _group;

    internal FewNamesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.NearestNamesOnly, Names);
        ModLog.Verbose($"FewNamesFeature: made, id={Id}");
    }

    /// <summary>CRW-06: has a switch of its own.</summary>
    internal static FeatureUnit Names { get; } = FeatureUnits.Make("CRW-06", FewNames.Forget,
        new HarmonyPatchPart("CRW-06", typeof(FewNamesPatch), "every player near has a name above the head",
            "EnemyHud.TestShow"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FewNamesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FewNamesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FewNamesFeature.Stop", _group.Stop());
    }
}
