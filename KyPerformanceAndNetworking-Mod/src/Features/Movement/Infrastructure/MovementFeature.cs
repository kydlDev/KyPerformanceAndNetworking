// MovementFeature.cs - Things that rest cost nothing, and ground and waves are asked less often (SIM-06, 07, 14, 15).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Movement.Infrastructure;

/// <summary>Things that rest cost nothing, and ground and waves are asked less often (SIM-06, 07, 14, 15).</summary>
internal sealed class MovementFeature : IFeature
{
    internal const string FeatureId = "movement";
    private readonly FeatureGroup _group;

    internal MovementFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterMovement, Resting, Ground, Standing, Waves,
            Sails, Touches, Looks);
        ModLog.Verbose($"MovementFeature: made, id={Id}");
    }

    /// <summary>SIM-06: things of other players that stand still.</summary>
    internal static FeatureUnit Resting { get; } = FeatureUnits.Make("SIM-06", RestingThings.Forget,
        new HarmonyPatchPart("SIM-06", typeof(RestingThingsPatch), "things that stand still are moved all the time",
            "ZSyncTransform.CustomFixedUpdate"));

    /// <summary>SIM-07: the ground below a creature, where it does not hurt.</summary>
    internal static FeatureUnit Ground { get; } = FeatureUnits.Make("SIM-07", () => { },
        new HarmonyPatchPart("SIM-07", typeof(GroundBelowPatch), "creatures look at the ground 50 times a second",
            "Character.UpdateLava"));

    /// <summary>SIM-14: trees, rocks and logs on unchanged ground.</summary>
    internal static FeatureUnit Standing { get; } = FeatureUnits.Make("SIM-14", StandingThings.Forget,
        new HarmonyPatchPart("SIM-14", typeof(StandsFallPatch), "trees and rocks are checked all the time",
            "StaticPhysics.CheckFall"),
        new HarmonyPatchPart("SIM-14", typeof(StandsPushPatch), "trees and rocks are checked all the time",
            "StaticPhysics.PushUp"));

    /// <summary>SIM-15: waves once per physics step.</summary>
    internal static FeatureUnit Waves { get; } = FeatureUnits.Make("SIM-15", WaveTurns.Forget,
        new HarmonyPatchPart("SIM-15", typeof(WaveTurnsPatch), "waves are calculated for every picture",
            "WaterVolume.UpdateFloaters"));

    /// <summary>EXT-03: the cloth of a sail.</summary>
    internal static FeatureUnit Sails { get; } = FeatureUnits.Make("EXT-03", ShipSails.Forget,
        new HarmonyPatchPart("EXT-03", typeof(SailPatch), "sails are set up again 50 times a second",
            "Ship.UpdateSailSize"));

    /// <summary>SIM-15b: touching bodies are told with one object.</summary>
    internal static FeatureUnit Touches { get; } = FeatureUnits.Make("SIM-15b", () => { },
        new ListenerPart("TouchLists", TouchLists.Begin, TouchLists.End));

    /// <summary>SIM-33: a look that depends on the place around it.</summary>
    internal static FeatureUnit Looks { get; } = FeatureUnits.Make("SIM-33", LookByPlacePatch.Forget,
        new HarmonyPatchPart("SIM-33", typeof(LookByPlacePatch), "some things ask for their place in every frame",
            "MaterialVariationWorld.Update"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MovementFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MovementFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MovementFeature.Stop", _group.Stop());
    }
}
