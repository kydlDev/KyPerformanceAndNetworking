// EnemySearchPatch.cs - A creature tests the nearest enemies first (SIM-09).

// kydl:read-only-observer - it reads creatures and answers which one is nearest; the game sets the target and moves
// them.

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A creature tests the nearest enemies first (SIM-09).</summary>
[HarmonyPatch(typeof(BaseAI), "FindEnemy")]
internal static class EnemySearchPatch
{
    internal static bool Prefix(BaseAI __instance, ref Character __result, out Character __state)
    {
        bool run;
        __state = null;
        try
        {
            __state = EnemySearch.Find(__instance);
            __result = __state;
            run = CheckMode.GameRunsToo(CreaturesFeature.Search);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"EnemySearchPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Search, ex);
            run = !LifecycleRules.IsAttached(CreaturesFeature.Search.State);
        }

        if (RuleLog.Due("EnemySearchPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EnemySearchPatch", RuleLog.DetailSeconds, $"EnemySearchPatch: the game's method runs={run}");
        }

        return run;
    }

    internal static void Postfix(BaseAI __instance, Character __result, Character __state, bool __runOriginal)
    {
        bool compare = CheckMode.CanCompare(CreaturesFeature.Search, __runOriginal);
        if (compare)
        {
            CreaturesFeature.Search.Compare(ReferenceEquals(__result, __state),
                $"{__instance.name}, ours={(__state ? __state.name : "nobody")}, " +
                $"game={(__result ? __result.name : "nobody")}");
        }

        if (RuleLog.Due("EnemySearchPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EnemySearchPatch.Postfix", RuleLog.DetailSeconds, $"EnemySearchPatch.Postfix: {compare}");
        }
    }
}
