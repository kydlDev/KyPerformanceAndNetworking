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
            new GameplayFeature("love-potion", () => GameplaySettings.LovePotionAttracts, PlayUnits.Potion),
            new GameplayFeature("fish-at-the-edge", () => GameplaySettings.NoFishBeyondEdge, PlayUnits.Fish),
            new GameplayFeature("tame-home", () => GameplaySettings.TamesForgetHome, PlayUnits.Home),
            new GameplayFeature("harvest", () => GameplaySettings.HarvestIntoInventory, PlayUnits.Harvest),
            new GameplayFeature("faster-ships", () => GameplaySettings.FasterShips, PlayUnits.Ships),
            new GameplayFeature("raids", () => GameplaySettings.RaidsEndOnTime, PlayUnits.Raids),
            new GameplayFeature("item-piles", () => GameplaySettings.MergeDroppedItems, ThingUnits.Piles),
            new GameplayFeature("far-marks", () => GameplaySettings.CorrectFarMarks, ThingUnits.Marks),
            new GameplayFeature("smoke-and-dust", () => GameplaySettings.LessSmokeAndDust, ThingUnits.Dust),
            new GameplayFeature("plant-light", () => GameplaySettings.PlantsGiveNoLight, ThingUnits.Glow),
            new GameplayFeature("bees", () => GameplaySettings.FewerBees, ThingUnits.Bees),
            new GameplayFeature("fair-defence", () => GameplaySettings.FairDefence, PlayUnits.Defence),
            new GameplayFeature("magic-shields", () => GameplaySettings.FairShields, PlayUnits.Shields),
            new GameplayFeature("high-ground", () => GameplaySettings.KeepHighGround, ThingUnits.Ground)
        };
        ModLog.Verbose($"GameplayFeature.All: returns {all.Length} feature(s)");
        return all;
    }
}
