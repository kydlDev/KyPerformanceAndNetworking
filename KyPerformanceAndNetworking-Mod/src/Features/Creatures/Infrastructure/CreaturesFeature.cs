// CreaturesFeature.cs - Creatures find their targets with less work (SIM-08 to SIM-10).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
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
            Turns, Paths, Contacts);
        ModLog.Verbose($"CreaturesFeature: made, id={Id}");
    }

    /// <summary>SIM-08: all kinds of creatures around a zone are counted in one go.</summary>
    internal static FeatureUnit Spawning { get; } = FeatureUnits.Make("SIM-08", SpawnCount.Forget,
        new HarmonyPatchPart("SIM-08", typeof(SpawnCountPatch), "creatures are counted once for every kind",
            "SpawnSystem.GetNrOfZDOInstances"));

    /// <summary>SIM-11: path maps only where something changed; needs the word of the ground (SIM-01).</summary>
    internal static FeatureUnit Paths { get; } = FeatureUnits.Make("SIM-11", PathMaps.Forget,
        new ListenerPart("GroundRebuilt", () =>
        {
            GroundSupport.Rebuilt += PathMaps.GroundRebuilt;
            FeatureBook.Ticked += PathMaps.Round;
        }, () =>
        {
            GroundSupport.Rebuilt -= PathMaps.GroundRebuilt;
            FeatureBook.Ticked -= PathMaps.Round;
        }),
        new HarmonyPatchPart("SIM-11", typeof(PathMapPatch), "path maps are built every five seconds",
            "Pathfinding.BuildTile"),
        new HarmonyPatchPart("SIM-11", typeof(NewPathPatch), "a herd looks for new ways in the same frame",
            "BaseAI.FindPath"),
        new HarmonyPatchPart("SIM-11", typeof(ThingAppearsPatch), "path maps are built every five seconds",
            "ZNetScene.AddInstance"),
        new HarmonyPatchPart("SIM-11", typeof(ThingGoesPatch), "path maps are built every five seconds",
            "ZNetView.OnDestroy"),
        new HarmonyPatchPart("SIM-11", typeof(DoorSwingsPatch), "path maps are built every five seconds",
            "Door.SetState"),
        new HarmonyPatchPart("SIM-11", typeof(PlaceAppearsPatch), "path maps are built every five seconds",
            "ZoneSystem.SpawnProxyLocation"));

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

    /// <summary>HRD-01: touching bodies are looked at without a new list each time.</summary>
    internal static FeatureUnit Contacts { get; } = FeatureUnits.Make("HRD-01", () => { },
        new HarmonyPatchPart("HRD-01", typeof(FootContactsPatch), "tight herds make much garbage",
            "Character.OnCollisionStay"));

    /// <summary>SIM-09: the nearest enemy first.</summary>
    internal static FeatureUnit Search { get; } = FeatureUnits.Make("SIM-09", EnemySearch.Forget,
        new HarmonyPatchPart("SIM-09", typeof(EnemySearchPatch), "creatures search their targets the game's way",
            "BaseAI.FindEnemy"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("CreaturesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("CreaturesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("CreaturesFeature.Stop", _group.Stop());
    }
}
