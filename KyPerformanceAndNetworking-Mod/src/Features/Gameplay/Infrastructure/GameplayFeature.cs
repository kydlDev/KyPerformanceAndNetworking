// GameplayFeature.cs - One change of the gameplay with its own switch in [Gameplay changes] (OPT-01 to 03, 05 to 08,
// FIX-21, FIX-24).

using System;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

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
        ThingUnits.Dust.EnterWorld = BuildingDust.Thin;
        ThingUnits.Glow.EnterWorld = PlantLights.DarkenAll;
        ThingUnits.Bees.EnterWorld = HiveBees.ThinAll;
        ThingUnits.Marks.EnterWorld = FarMarks.Begin;
        PlayUnits.Shields.EnterWorld = ShieldCasters.Begin;
        ThingUnits.Ground.EnterWorld = HighGround.Begin;
        IFeature[] all =
        {
            new GameplayFeature("love-potion", () => ModSettings.LovePotionAttracts, PlayUnits.Potion),
            new GameplayFeature("fish-at-the-edge", () => ModSettings.NoFishBeyondEdge, PlayUnits.Fish),
            new GameplayFeature("tame-home", () => ModSettings.TamesForgetHome, PlayUnits.Home),
            new GameplayFeature("harvest", () => ModSettings.HarvestIntoInventory, PlayUnits.Harvest),
            new GameplayFeature("faster-ships", () => ModSettings.FasterShips, PlayUnits.Ships),
            new GameplayFeature("raids", () => ModSettings.RaidsEndOnTime, PlayUnits.Raids),
            new GameplayFeature("item-piles", () => ModSettings.MergeDroppedItems, ThingUnits.Piles),
            new GameplayFeature("far-marks", () => ModSettings.CorrectFarMarks, ThingUnits.Marks),
            new GameplayFeature("smoke-and-dust", () => ModSettings.LessSmokeAndDust, ThingUnits.Dust),
            new GameplayFeature("plant-light", () => ModSettings.PlantsGiveNoLight, ThingUnits.Glow),
            new GameplayFeature("bees", () => ModSettings.FewerBees, ThingUnits.Bees),
            new GameplayFeature("fair-defence", () => ModSettings.FairDefence, PlayUnits.Defence),
            new GameplayFeature("magic-shields", () => ModSettings.FairShields, PlayUnits.Shields),
            new GameplayFeature("high-ground", () => ModSettings.KeepHighGround, ThingUnits.Ground)
        };
        ModLog.Verbose($"GameplayFeature.All: returns {all.Length} feature(s)");
        return all;
    }
}
