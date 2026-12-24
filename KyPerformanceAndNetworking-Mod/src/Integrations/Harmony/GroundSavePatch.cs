// GroundSavePatch.cs - Changed ground is stored once per frame (NET-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Changed ground is stored once per frame (NET-07).</summary>
[HarmonyPatch(typeof(TerrainComp), "Save")]
internal static class GroundSavePatch
{
    internal static bool Prefix(TerrainComp __instance, bool paintOnly)
    {
        bool run = true;
        try
        {
            run = GroundSaves.Now(__instance, paintOnly);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundSavePatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Ground, ex);
        }

        if (RuleLog.Due("GroundSavePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSavePatch", RuleLog.DetailSeconds, $"GroundSavePatch: the game's method runs={run}, " +
                                                                    $"frame {Time.frameCount}");
        }

        return run;
    }
}
