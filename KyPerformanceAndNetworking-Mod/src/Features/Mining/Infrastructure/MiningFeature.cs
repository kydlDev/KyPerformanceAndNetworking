// MiningFeature.cs - Mining a large deposit costs less (EXT-01).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Mining.Infrastructure;

/// <summary>Mining a large deposit costs less (EXT-01).</summary>
internal sealed class MiningFeature : IFeature
{
    internal const string FeatureId = "mining";
    private readonly FeatureGroup _group;

    internal MiningFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterMining, Shapes, Falls, Reading,
            SameShapes);
        ModLog.Verbose($"MiningFeature: made, id={Id}");
    }

    /// <summary>EXT-01: one new shape per frame.</summary>
    internal static FeatureUnit Shapes { get; } = FeatureUnits.Make("EXT-01a", DepositShapes.Finish,
        new ListenerPart("DepositShapes", () => FeatureBook.Ticked += DepositShapes.Round,
            () => FeatureBook.Ticked -= DepositShapes.Round),
        new HarmonyPatchPart("EXT-01a", typeof(DepositPartPatch), "a deposit is built again for every part",
            "MineRock5.RPC_SetAreaHealth"));

    /// <summary>EXT-01 and CRW-07: one look for support per frame, and a fall over several frames.</summary>
    internal static FeatureUnit Falls { get; } = FeatureUnits.Make("EXT-01b", DepositFalls.Finish,
        new ListenerPart("DepositFalls", () => FeatureBook.Ticked += DepositFalls.Round,
            () => FeatureBook.Ticked -= DepositFalls.Round),
        new HarmonyPatchPart("EXT-01b", typeof(DepositLookPatch), "a deposit breaks in one frame",
            "MineRock5.CheckSupport"),
        new HarmonyPatchPart("EXT-01b", typeof(DepositBreakPatch), "a deposit breaks in one frame",
            "MineRock5.DamageArea"));

    /// <summary>REN-03, last part: undamaged deposits of one kind share one shape.</summary>
    internal static FeatureUnit SameShapes { get; } = FeatureUnits.Make("REN-03a", SharedDeposits.Forget,
        new HarmonyPatchPart("REN-03a", typeof(SharedDepositPatch), "every deposit builds its own shape",
            "MineRock5.UpdateMesh"));

    /// <summary>EXT-01: the health of all parts is only read again when it changed.</summary>
    internal static FeatureUnit Reading { get; } = FeatureUnits.Make("EXT-01c", () => { },
        new HarmonyPatchPart("EXT-01c", typeof(DepositHealthPatch), "a deposit is read again on every hit",
            "MineRock5.LoadHealth"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MiningFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MiningFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MiningFeature.Stop", _group.Stop());
    }
}
