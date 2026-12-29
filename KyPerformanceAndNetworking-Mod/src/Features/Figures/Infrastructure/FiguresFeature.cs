// FiguresFeature.cs - Leaves out figures whose data did not change (SIM-21, SIM-22).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>Leaves out figures whose data did not change (SIM-21, SIM-22).</summary>
internal sealed class FiguresFeature : IFeature
{
    internal const string FeatureId = "figures";
    private readonly FeatureGroup _group;

    internal FiguresFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterEquipmentAndAnimation, Animation, Equipment,
            Doors, Sums);
        ModLog.Verbose($"FiguresFeature: made, id={Id}");
    }

    /// <summary>SIM-21: animation values of figures that other players run.</summary>
    internal static FeatureUnit Animation { get; } = FeatureUnits.Make("SIM-21", AnimationSyncPatch.Forget,
        new HarmonyPatchPart("SIM-21", typeof(AnimationSyncPatch), "animation values are set again all the time",
            "ZSyncAnimation.SyncParameters"));

    /// <summary>SIM-22: worn gear, hair and skin.</summary>
    internal static FeatureUnit Equipment { get; } = FeatureUnits.Make("SIM-22", EquipmentPatch.Forget,
        new HarmonyPatchPart("SIM-22", typeof(EquipmentPatch), "worn gear is read again in every frame",
            "VisEquipment.UpdateVisuals"),
        new HarmonyPatchPart("SIM-22", typeof(FigureColorsPatch), "skin and hair are set again in every frame",
            "VisEquipment.UpdateColors"));

    /// <summary>SIM-38: what worn things change.</summary>
    internal static FeatureUnit Sums { get; } = FeatureUnits.Make("SIM-38", () => { },
        new HarmonyPatchPart("SIM-38", typeof(EquipmentSumsPatch), "worn things make garbage in every step",
            "Player.UpdateModifiers"));

    /// <summary>SIM-30: doors that stand still.</summary>
    internal static FeatureUnit Doors { get; } = FeatureUnits.Make("SIM-30", RestingDoors.Forget,
        new HarmonyPatchPart("SIM-30", typeof(RestingDoorsPatch), "doors that stand still are animated all the time",
            "Door.UpdateState"));

    /// <summary>CRW-02: far figures of a crowd are animated less often; has a switch of its own.</summary>
    internal static FeatureUnit Far { get; } = FeatureUnits.Make("CRW-02", FarFigures.Forget,
        new ListenerPart("FarFigures", () => FeatureBook.Listen(FarFigures.Round),
            () => FeatureBook.Quit(FarFigures.Round)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FiguresFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FiguresFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FiguresFeature.Stop", _group.Stop());
    }
}
