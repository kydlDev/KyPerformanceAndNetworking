// NearestPlayerPatch.cs - The nearest player, from places that were read once per step (SIM-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The nearest player, from places that were read once per step (SIM-10).</summary>
[HarmonyPatch(typeof(Player), nameof(Player.GetClosestPlayer))]
internal static class NearestPlayerPatch
{
    internal static bool Prefix(Vector3 point, float maxRange, ref Player __result, out Player __state,
        bool __runOriginal)
    {
        bool run;
        try
        {
            // an answer another mod has already given stays, for example for a player nobody may notice
            __result = __runOriginal ? PlayerSpots.Nearest(point, maxRange) : __result;
            run = CheckMode.GameRunsToo(CreaturesFeature.Players);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"NearestPlayerPatch: the game looks itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Players, ex);
            run = !LifecycleRules.IsAttached(CreaturesFeature.Players.State);
        }

        __state = __result;
        if (RuleLog.Due("NearestPlayerPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestPlayerPatch", RuleLog.DetailSeconds, $"NearestPlayerPatch: the game looks too={run}");
        }

        return run;
    }

    internal static void Postfix(Player __result, Player __state, bool __runOriginal)
    {
        bool compare = CheckMode.CanCompare(CreaturesFeature.Players, __runOriginal);
        if (compare)
        {
            CreaturesFeature.Players.Compare(__state == __result, $"ours {__state?.name}, game {__result?.name}");
        }

        if (RuleLog.Due("NearestPlayerPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NearestPlayerPatch.Postfix", RuleLog.DetailSeconds, $"NearestPlayerPatch.Postfix: " +
                                                                               $"{compare}");
        }
    }
}
