// ObjectRemovalPatch.cs - Objects out of reach are removed over several frames (STR-03).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Objects out of reach are removed over several frames (STR-03).</summary>
[HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
internal static class ObjectRemovalPatch
{
    internal static bool Prefix(ZNetScene __instance, List<ZDO> currentNearObjects,
        List<ZDO> currentDistantObjects)
    {
        bool run;
        try
        {
            ObjectRemoval.Run(__instance, currentNearObjects, currentDistantObjects);
            run = !LifecycleRules.IsAttached(LoadingFeature.Removal.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ObjectRemovalPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Removal, ex);
            run = !LifecycleRules.IsAttached(LoadingFeature.Removal.State);
        }

        if (RuleLog.Due("ObjectRemovalPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ObjectRemovalPatch", RuleLog.DetailSeconds, $"ObjectRemovalPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }
}
