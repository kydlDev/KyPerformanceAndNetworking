// StreamStartPatch.cs - Where a stream begins is calculated on several cores (STR-20).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Where a stream begins is calculated on several cores (STR-20).</summary>
[HarmonyPatch(typeof(WorldGenerator), "FindStreamStartPoint")]
internal static class StreamStartPatch
{
    // __args only here: in a postfix it would put the old values over what the game has found
    internal static bool Prefix(WorldGenerator __instance, object[] __args, ref bool __result)
    {
        bool run = true;
        Random.State dice = Random.state;
        try
        {
            run = !StreamSearch.TryStart(__instance, __args, ref __result);
        }
        catch (Exception ex)
        {
            Random.state = dice;
            ModLog.Warn($"StreamStartPatch: the game looks itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.WorldMap, ex);
        }

        if (RuleLog.Due("StreamStartPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StreamStartPatch", RuleLog.DetailSeconds, $"StreamStartPatch: returns {run}");
        }

        return run;
    }

    internal static void Postfix(Vector2 p, float starth, bool __result, bool __runOriginal)
    {
        if (__runOriginal)
        {
            StreamSearch.Compare(__result, p, starth);
        }

        if (RuleLog.Due("StreamStartPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StreamStartPatch.Postfix", RuleLog.DetailSeconds,
                $"StreamStartPatch.Postfix: the game looked={__runOriginal}");
        }
    }
}
