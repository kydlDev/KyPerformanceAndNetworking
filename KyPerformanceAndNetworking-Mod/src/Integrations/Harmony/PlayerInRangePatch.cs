// PlayerInRangePatch.cs - Is a player in range? From places that were read once per step (SIM-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Is a player in range? From places that were read once per step (SIM-10).</summary>
[HarmonyPatch(typeof(Player), nameof(Player.IsPlayerInRange), typeof(Vector3), typeof(float))]
internal static class PlayerInRangePatch
{
    internal static bool Prefix(Vector3 point, float range, ref bool __result, out bool __state, bool __runOriginal)
    {
        bool run;
        try
        {
            // an answer another mod has already given stays
            __result = __runOriginal ? PlayerSpots.AnyWithin(point, range) : __result;
            run = CheckMode.GameRunsToo(CreaturesFeature.Players);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PlayerInRangePatch: the game looks itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Players, ex);
            run = !LifecycleRules.IsAttached(CreaturesFeature.Players.State);
        }

        __state = __result;
        if (RuleLog.Due("PlayerInRangePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayerInRangePatch", RuleLog.DetailSeconds, $"PlayerInRangePatch: the game looks too={run}");
        }

        return run;
    }

    internal static void Postfix(bool __result, bool __state, bool __runOriginal)
    {
        bool compare = CheckMode.CanCompare(CreaturesFeature.Players, __runOriginal);
        if (compare)
        {
            CreaturesFeature.Players.Compare(__state == __result, $"ours {__state}, game {__result}");
        }

        if (RuleLog.Due("PlayerInRangePatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayerInRangePatch.Postfix", RuleLog.DetailSeconds, $"PlayerInRangePatch.Postfix: " +
                                                                               $"{compare}");
        }
    }
}
