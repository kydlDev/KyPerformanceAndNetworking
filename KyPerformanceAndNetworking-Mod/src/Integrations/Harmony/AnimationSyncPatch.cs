// AnimationSyncPatch.cs - Animation values of a figure another player runs are only set after its data changed
// (SIM-21).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Animation values of a figure another player runs are only set after its data changed (SIM-21).</summary>
[HarmonyPatch(typeof(ZSyncAnimation), "SyncParameters")]
internal static class AnimationSyncPatch
{
    // seconds: a full refresh repairs what somebody else changed; speeds glide to their value for a moment
    private const double FullSeconds = 1d, SettleSeconds = 1.5d;
    private static readonly RefreshMemory Memory = new(FullSeconds, SettleSeconds);

    internal static void Forget()
    {
        ModLog.Verbose($"AnimationSyncPatch.Forget: {Memory.Count} figure(s)");
        Memory.Clear();
    }

    internal static bool Prefix(ZSyncAnimation __instance, bool init, ZNetView ___m_nview)
    {
        bool run;
        try
        {
            run = init || ___m_nview.IsOwner() ||
                  Memory.IsDue(__instance.GetInstanceID(), ___m_nview.GetZDO().DataRevision, Time.timeAsDouble);
            FiguresFeature.Animation.Counter.Count(run);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"AnimationSyncPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FiguresFeature.Animation, ex);
            run = !LifecycleRules.IsAttached(FiguresFeature.Animation.State);
        }

        if (RuleLog.Due("AnimationSyncPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AnimationSyncPatch", RuleLog.DetailSeconds, $"AnimationSyncPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }
}
