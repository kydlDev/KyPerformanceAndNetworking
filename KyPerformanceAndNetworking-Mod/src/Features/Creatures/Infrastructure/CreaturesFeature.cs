// CreaturesFeature.cs - Creatures find their targets with less work (SIM-09).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>Creatures find their targets with less work (SIM-09).</summary>
internal sealed class CreaturesFeature : IFeature
{
    internal const string FeatureId = "creatures";
    private readonly FeatureGroup _group;

    internal CreaturesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterCreatureTargeting, Search);
        ModLog.Verbose($"CreaturesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>SIM-09: the nearest enemy first.</summary>
    internal static FeatureUnit Search { get; } = FeatureUnits.Make("SIM-09", EnemySearch.Forget,
        new HarmonyPatchPart("SIM-09", typeof(EnemySearchPatch), "creatures search their targets the game's way",
            "BaseAI.FindEnemy"));
}
