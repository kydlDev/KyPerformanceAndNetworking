// CreaturesFeature.cs - Creatures find their targets with less work (SIM-08 to SIM-10).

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
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterCreatureTargeting, Search, Spawning, Players,
            Turns);
        ModLog.Verbose($"CreaturesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>SIM-08: all kinds of creatures around a zone are counted in one go.</summary>
    internal static FeatureUnit Spawning { get; } = FeatureUnits.Make("SIM-08", SpawnCount.Forget,
        new HarmonyPatchPart("SIM-08", typeof(SpawnCountPatch), "creatures are counted once for every kind",
            "SpawnSystem.GetNrOfZDOInstances"));

    /// <summary>EXT-05: a group appears over several frames.</summary>
    internal static FeatureUnit Turns { get; } = FeatureUnits.Make("EXT-05", SpawnTurns.Finish,
        new ListenerPart("SpawnTurns", () => FeatureBook.Ticked += SpawnTurns.Round,
            () => FeatureBook.Ticked -= SpawnTurns.Round),
        new HarmonyPatchPart("EXT-05", typeof(SpawnTurnsPatch), "a wave of a raid appears in one frame",
            "SpawnSystem.Spawn"),
        new HarmonyPatchPart("EXT-05", typeof(SpawnExpectedPatch), "a wave of a raid appears in one frame",
            "SpawnSystem.HaveInstanceInRange"));

    /// <summary>SIM-10: the places of all players are read once per step.</summary>
    internal static FeatureUnit Players { get; } = FeatureUnits.Make("SIM-10", PlayerSpots.Forget,
        new HarmonyPatchPart("SIM-10", typeof(NearestPlayerPatch), "every creature looks for the players itself",
            "Player.GetClosestPlayer"),
        new HarmonyPatchPart("SIM-10", typeof(PlayerInRangePatch), "every creature looks for the players itself",
            "Player.IsPlayerInRange"));

    /// <summary>SIM-09: the nearest enemy first.</summary>
    internal static FeatureUnit Search { get; } = FeatureUnits.Make("SIM-09", EnemySearch.Forget,
        new HarmonyPatchPart("SIM-09", typeof(EnemySearchPatch), "creatures search their targets the game's way",
            "BaseAI.FindEnemy"));
}
