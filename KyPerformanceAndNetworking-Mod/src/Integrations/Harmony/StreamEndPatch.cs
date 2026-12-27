// StreamEndPatch.cs - Where a stream ends is calculated on several cores (STR-20).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Where a stream ends is calculated on several cores (STR-20).</summary>
[HarmonyPatch(typeof(WorldGenerator), "FindStreamEndPoint")]
internal static class StreamEndPatch
{
    // __args only here: in a postfix it would put the old values over what the game has found
    internal static bool Prefix(WorldGenerator __instance, object[] __args, ref bool __result)
    {
        bool run = true;
        Random.State dice = Random.state;
        try
        {
            run = !StreamSearch.TryEnd(__instance, __args, ref __result);
        }
        catch (Exception ex)
        {
            Random.state = dice;
            ModLog.Warn($"StreamEndPatch: the game looks itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.WorldMap, ex);
        }

        if (RuleLog.Due("StreamEndPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StreamEndPatch", RuleLog.DetailSeconds, $"StreamEndPatch: returns {run}");
        }

        return run;
    }

    internal static void Postfix(Vector2 end, bool __result, bool __runOriginal)
    {
        if (__runOriginal)
        {
            StreamSearch.Compare(__result, end, null);
        }

        if (RuleLog.Due("StreamEndPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StreamEndPatch.Postfix", RuleLog.DetailSeconds,
                $"StreamEndPatch.Postfix: the game looked={__runOriginal}");
        }
    }
}
