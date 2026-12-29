// SlowFramesFeature.cs - A way out when slow frames and physics make each other slower (SIM-25). Off by default.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;

/// <summary>A way out when slow frames and physics make each other slower (SIM-25). Off by default.</summary>
internal sealed class SlowFramesFeature : IFeature
{
    internal const string FeatureId = "slow-frames";
    private readonly FeatureGroup _group;

    internal SlowFramesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => GameplaySettings.SlowMotionInsteadOfFreezes, Brake);
        ModLog.Verbose($"SlowFramesFeature: made, id={Id}");
    }

    /// <summary>SIM-25: a limit for physics while the frames are very slow.</summary>
    internal static FeatureUnit Brake { get; } = FeatureUnits.Make("SIM-25", CatchUpLimit.Forget,
        new HarmonyPatchPart("SIM-25", typeof(CatchUpLimitPatch), "very slow frames can last longer", "Game.Update"));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("SlowFramesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("SlowFramesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("SlowFramesFeature.Stop", _group.Stop());
    }
}
