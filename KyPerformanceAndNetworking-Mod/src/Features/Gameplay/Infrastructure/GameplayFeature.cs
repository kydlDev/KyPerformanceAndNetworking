// GameplayFeature.cs - One change of the gameplay with its own switch in [Gameplay changes] (OPT-01 to 03, 05 to 08,
// FIX-21, FIX-24).

using System;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

/// <summary>
///     One change of the gameplay with its own switch in [Gameplay changes], all off by default (OPT-01 to 03, 05 to
///     08). OPT-04 is part of the building checks.
/// </summary>
internal sealed class GameplayFeature : IFeature
{
    private readonly FeatureGroup _group;

    private GameplayFeature(string id, Func<ConfigEntry<bool>> ownSwitch, FeatureUnit unit)
    {
        Id = id;
        _group = new FeatureGroup(id, ownSwitch, unit);
        ModLog.Verbose($"GameplayFeature: made, id={Id}");
    }

    /// <summary>OPT-01: a love potion attracts its creature.</summary>
    internal static FeatureUnit Potion { get; } = FeatureUnits.Make("OPT-01", () => { },
        new HarmonyPatchPart("OPT-01", typeof(LureNoticePatch), "love potions do not attract", "SpawnSystem.UpdateSpa" +
            "wning"),
        new HarmonyPatchPart("OPT-01", typeof(LureSpawnPatch), "love potions do not attract",
            "SpawnSystem.UpdateSpawnList"));

    /// <summary>OPT-02: no fish beyond the world edge.</summary>
    internal static FeatureUnit Fish { get; } = FeatureUnits.Make("OPT-02", () => { },
        new HarmonyPatchPart("OPT-02", typeof(FishAtEdgePatch), "fish appear beyond the world edge",
            "SpawnSystem.IsSpawnPointGood"));

    /// <summary>OPT-03: a tame animal has no old home that ends its chase.</summary>
    internal static FeatureUnit Home { get; } = FeatureUnits.Make("OPT-03", () => { },
        new HarmonyPatchPart("OPT-03", typeof(TameHomePatch), "tames give up far from their old home",
            "MonsterAI.UpdateTarget"));

    /// <summary>OPT-05: crops go into the inventory.</summary>
    internal static FeatureUnit Harvest { get; } = FeatureUnits.Make("OPT-05", CropPickup.Forget,
        new HarmonyPatchPart("OPT-05", typeof(HarvestPatch), "crops fall to the ground", "Pickable.RPC_Pick"),
        new HarmonyPatchPart("OPT-05", typeof(CropDropPatch), "crops fall to the ground", "Pickable.Drop"));

    /// <summary>FIX-24: raids end on time and stay in their area.</summary>
    internal static FeatureUnit Raids { get; } = FeatureUnits.Make("FIX-24", () => { },
        new HarmonyPatchPart("FIX-24", typeof(RaidClockPatch), "raids wait for the players to come back",
            "RandomEvent.Update"),
        new HarmonyPatchPart("FIX-24", typeof(RaidSpawnPatch), "raid creatures also appear outside the raid",
            "SpawnSystem.FindBaseSpawnPoint"));

    /// <summary>SIM-19: equal items on the ground become one stack.</summary>
    internal static FeatureUnit Piles { get; } = FeatureUnits.Make("SIM-19", () => { },
        new HarmonyPatchPart("SIM-19", typeof(ItemPilesPatch), "equal items on the ground stay apart",
            "ItemDrop.SlowUpdate"));

    /// <summary>FIX-30: objects that are wrongly marked as visible from afar. Changes the saved world.</summary>
    internal static FeatureUnit Marks { get; } = FeatureUnits.Make("FIX-30", FarMarks.Forget,
        new ListenerPart("FarMarks", () => FeatureBook.Ticked += FarMarks.Round,
            () => FeatureBook.Ticked -= FarMarks.Round));

    /// <summary>OPT-06: less smoke in the open, less dust from building.</summary>
    internal static FeatureUnit Dust { get; } = FeatureUnits.Make("OPT-06", BuildingDust.Forget,
        new HarmonyPatchPart("OPT-06", typeof(SmokePatch), "all smoke is made", "SmokeSpawner.Spawn"));

    /// <summary>OPT-07: glowing plants give no light.</summary>
    internal static FeatureUnit Glow { get; } = FeatureUnits.Make("OPT-07", PlantLights.Restore,
        new HarmonyPatchPart("OPT-07", typeof(PlantLightPatch), "glowing plants give light", "Pickable.Awake"),
        new HarmonyPatchPart("OPT-07", typeof(SaplingLightPatch), "glowing plants give light", "Plant.Awake"));

    /// <summary>FIX-21: magic shields lose only what hurts, and the caster gets the skill.</summary>
    internal static FeatureUnit Shields { get; } = FeatureUnits.Make("FIX-21", ShieldCasters.Forget,
        new HarmonyPatchPart("FIX-21", typeof(ShieldLossPatch), "axes and pickaxes wear shields down faster",
            "SE_Shield.OnDamaged"),
        new HarmonyPatchPart("FIX-21", typeof(ShieldCasterPatch), "the one who wears a shield gets the skill",
            "StatusEffect.SetAttacker"),
        new HarmonyPatchPart("FIX-21", typeof(ShieldBreakPatch), "the one who wears a shield gets the skill",
            "SE_Shield.IsDone"));

    /// <summary>OPT-08: few bees at a hive.</summary>
    internal static FeatureUnit Bees { get; } = FeatureUnits.Make("OPT-08", HiveBees.Restore,
        new HarmonyPatchPart("OPT-08", typeof(BeehivePatch), "all bees are shown", "Beehive.Awake"));

    /// <summary>OPT-09: ground higher or deeper than 8 m stays.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("OPT-09", HighGround.Forget,
        new HarmonyPatchPart("OPT-09", typeof(GroundHeightPatch), "ground beyond 8 m is cut off", "TerrainComp.ApplyT" +
            "oHeightmap")
        {
            WorksBesideOthers = true
        },
        new HarmonyPatchPart("OPT-09", typeof(GroundLevelPatch), "ground beyond 8 m is cut off", "TerrainComp.LevelTe" +
            "rrain")
        {
            WorksBesideOthers = true
        },
        new HarmonyPatchPart("OPT-09", typeof(GroundRaisePatch), "ground beyond 8 m is cut off", "TerrainComp.RaiseTe" +
            "rrain")
        {
            WorksBesideOthers = true
        },
        new ListenerPart("HighGround", () => FeatureBook.Ticked += HighGround.Round,
            () => FeatureBook.Ticked -= HighGround.Round));

    public string Id { get; }

    public bool IsEnabled()
    {
        return RuleLog.Decision("GameplayFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("GameplayFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("GameplayFeature.Stop", _group.Stop());
    }

    internal static IFeature[] All()
    {
        Dust.EnterWorld = BuildingDust.Thin;
        Glow.EnterWorld = PlantLights.DarkenAll;
        Bees.EnterWorld = HiveBees.ThinAll;
        Marks.EnterWorld = FarMarks.Begin;
        Shields.EnterWorld = ShieldCasters.Begin;
        Ground.EnterWorld = HighGround.Begin;
        IFeature[] all =
        {
            new GameplayFeature("love-potion", () => ModSettings.LovePotionAttracts, Potion),
            new GameplayFeature("fish-at-the-edge", () => ModSettings.NoFishBeyondEdge, Fish),
            new GameplayFeature("tame-home", () => ModSettings.TamesForgetHome, Home),
            new GameplayFeature("harvest", () => ModSettings.HarvestIntoInventory, Harvest),
            new GameplayFeature("raids", () => ModSettings.RaidsEndOnTime, Raids),
            new GameplayFeature("item-piles", () => ModSettings.MergeDroppedItems, Piles),
            new GameplayFeature("far-marks", () => ModSettings.CorrectFarMarks, Marks),
            new GameplayFeature("smoke-and-dust", () => ModSettings.LessSmokeAndDust, Dust),
            new GameplayFeature("plant-light", () => ModSettings.PlantsGiveNoLight, Glow),
            new GameplayFeature("bees", () => ModSettings.FewerBees, Bees),
            new GameplayFeature("magic-shields", () => ModSettings.FairShields, Shields),
            new GameplayFeature("high-ground", () => ModSettings.KeepHighGround, Ground)
        };
        ModLog.Verbose($"GameplayFeature.All: returns {all.Length} feature(s)");
        return all;
    }
}
