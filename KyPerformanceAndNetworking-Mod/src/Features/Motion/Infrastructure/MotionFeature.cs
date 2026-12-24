// MotionFeature.cs - Figures of others move evenly (MOT-01 to MOT-03, MOT-06). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>Figures of others move evenly (MOT-01 to MOT-03, MOT-06). Off until its look is approved.</summary>
internal sealed class MotionFeature : IFeature
{
    internal const string FeatureId = "motion";
    private readonly FeatureGroup _group;

    internal MotionFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.EvenMovement, Figures);
        ModLog.Verbose($"MotionFeature: made, id={Id}");
    }

    /// <summary>MOT-02: figures of others, drawn between known places.</summary>
    internal static FeatureUnit Figures { get; } = FeatureUnits.Make("MOT-02", SmoothFigures.Forget,
        new ListenerPart("SmoothFigures", () => FeatureBook.Ticked += SmoothFigures.Round,
            () => FeatureBook.Ticked -= SmoothFigures.Round),
        new HarmonyPatchPart("MOT-02", typeof(SmoothFigurePatch), "other players move as in the game",
            "ZSyncTransform.SyncPosition"),
        new HarmonyPatchPart("MOT-02", typeof(LateActionPatch), "other players move as in the game",
            "ZSyncAnimation.RPC_SetTrigger"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("MotionFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("MotionFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("MotionFeature.Stop", _group.Stop());
    }
}
