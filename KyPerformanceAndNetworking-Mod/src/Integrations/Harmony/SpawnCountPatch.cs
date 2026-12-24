// SpawnCountPatch.cs - Counts all kinds of creatures around a zone in one go (SIM-08).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Counts all kinds of creatures around a zone in one go (SIM-08).</summary>
[HarmonyPatch(typeof(SpawnSystem), nameof(SpawnSystem.GetNrOfZDOInstances))]
internal static class SpawnCountPatch
{
    internal static bool Prefix(GameObject prefab, List<ZDO> ZDOs, bool eventCreaturesOnly, ref int __result,
        out int __state)
    {
        bool run;
        try
        {
            __result = SpawnCount.Of(prefab, ZDOs, eventCreaturesOnly);
            run = CheckMode.GameRunsToo(CreaturesFeature.Spawning);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SpawnCountPatch: the game counts itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Spawning, ex);
            run = !LifecycleRules.IsAttached(CreaturesFeature.Spawning.State);
        }

        __state = __result;
        if (RuleLog.Due("SpawnCountPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnCountPatch", RuleLog.DetailSeconds, $"SpawnCountPatch: the game counts too={run}");
        }

        return run;
    }

    internal static void Postfix(GameObject prefab, int __result, int __state, bool __runOriginal)
    {
        bool compare = CheckMode.CanCompare(CreaturesFeature.Spawning, __runOriginal);
        if (compare)
        {
            CreaturesFeature.Spawning.Compare(__state == __result, $"{prefab.name}: ours {__state}, game {__result}");
        }

        if (RuleLog.Due("SpawnCountPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnCountPatch.Postfix", RuleLog.DetailSeconds, $"SpawnCountPatch.Postfix: {compare}");
        }
    }
}
