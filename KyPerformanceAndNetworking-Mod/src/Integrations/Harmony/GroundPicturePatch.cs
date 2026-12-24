// GroundPicturePatch.cs - The picture of the ground: prepared, by time or not at all (STR-10, STR-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The picture of the ground: prepared, by time or not at all (STR-10, STR-11).</summary>
[HarmonyPatch(typeof(Heightmap), "RebuildRenderMesh")]
internal static class GroundPicturePatch
{
    internal static bool Prefix(Heightmap __instance, Mesh ___m_renderMesh)
    {
        bool run = true;
        try
        {
            run = GroundShapes.MustDraw(__instance, ___m_renderMesh) && !DistantGround.TryShow(__instance);
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"GroundPicturePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Shapes, ex);
        }

        if (RuleLog.Due("GroundPicturePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundPicturePatch", RuleLog.DetailSeconds, $"GroundPicturePatch: returns {run}");
        }

        return run;
    }

    internal static void Postfix(Heightmap __instance)
    {
        try
        {
            if (CheckMode.On)
            {
                DistantGround.Check(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundPicturePatch.Postfix: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.FarLand, ex);
        }

        if (RuleLog.Due("GroundPicturePatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundPicturePatch.Postfix", RuleLog.DetailSeconds, $"GroundPicturePatch.Postfix: " +
                                                                               $"check={CheckMode.On}");
        }
    }
}
