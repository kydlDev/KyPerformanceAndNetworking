// StationsFeature.cs - Smelters make up for lost time in one go, chests are read only when they changed (SIM-17,
// SIM-18).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Stations.Infrastructure;

/// <summary>
///     Smelters make up for lost time in one go, chests are read only when they changed (SIM-17, SIM-18).
/// </summary>
internal sealed class StationsFeature : IFeature
{
    internal const string FeatureId = "stations";
    private const string ReadAgain = "chests on ships and carts are read again every second";
    private readonly FeatureGroup _group;

    internal StationsFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterSmeltersAndChests, CatchUp, Ovens, Collectors,
            Contents);
        ModLog.Verbose($"StationsFeature: made, id={Id}");
    }

    /// <summary>SIM-17, first part: the time a smelter was out of reach.</summary>
    internal static FeatureUnit CatchUp { get; } = FeatureUnits.Make("SIM-17", IdleTimes.Forget,
        new HarmonyPatchPart("SIM-17", typeof(SmelterCatchUpPatch), "coming back to many smelters can freeze",
            "Smelter.UpdateSmelter"));

    /// <summary>SIM-17: empty cooking stations.</summary>
    internal static FeatureUnit Ovens { get; } = FeatureUnits.Make("SIM-17b", () => { },
        new HarmonyPatchPart("SIM-17b", typeof(IdleOvenPatch), "empty cooking stations are sent every second",
            "CookingStation.GetDeltaTime"));

    /// <summary>SIM-17: beehives and sap collectors.</summary>
    internal static FeatureUnit Collectors { get; } = FeatureUnits.Make("SIM-17c", () => { },
        new HarmonyPatchPart("SIM-17c", typeof(SlowBeehivePatch), "every beehive is sent every ten seconds",
            "Beehive.GetTimeSinceLastUpdate"),
        new HarmonyPatchPart("SIM-17c", typeof(SlowSapPatch), "every sap collector is sent every five seconds",
            "SapCollector.GetTimeSinceLastUpdate"));

    /// <summary>SIM-18, first part: the content of chests, ships and carts.</summary>
    internal static FeatureUnit Contents { get; } = FeatureUnits.Make("SIM-18", ContentMemory.Forget,
        new HarmonyPatchPart("SIM-18", typeof(ContentReadPatch), ReadAgain, "Container.Load"),
        new HarmonyPatchPart("SIM-18", typeof(ContentChangedPatch), ReadAgain, "Container.OnContainerChanged"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("StationsFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("StationsFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("StationsFeature.Stop", _group.Stop());
    }
}
