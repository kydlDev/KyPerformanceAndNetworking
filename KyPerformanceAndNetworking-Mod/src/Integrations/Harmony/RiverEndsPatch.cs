// RiverEndsPatch.cs - Between which lakes a river can flow is calculated on several cores (STR-20).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Between which lakes a river can flow is calculated on several cores (STR-20).</summary>
[HarmonyPatch(typeof(WorldGenerator), "FindRandomRiverEnd")]
internal static class RiverEndsPatch
{
    internal static void Prefix(WorldGenerator __instance, List<Vector2> points, Vector2 p, float maxDistance,
        float heightLimit, float checkStep)
    {
        try
        {
            RiverSearch.Look(__instance, points, p, (maxDistance, heightLimit), checkStep);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RiverEndsPatch: the game looks itself - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.WorldMap, ex);
        }

        if (RuleLog.Due("RiverEndsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RiverEndsPatch", RuleLog.DetailSeconds, $"RiverEndsPatch: from {p.x:0}/{p.y:0}");
        }
    }
}
