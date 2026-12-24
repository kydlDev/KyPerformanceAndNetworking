// SmokePatch.cs - A fire in the open makes only one puff of smoke in three (OPT-06).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A fire in the open makes only one puff of smoke in three (OPT-06).</summary>
[HarmonyPatch(typeof(SmokeSpawner), "Spawn")]
internal static class SmokePatch
{
    internal static bool Prefix(SmokeSpawner __instance, float time, ref float ___m_lastSpawnTime)
    {
        bool make = true;
        try
        {
            make = !BuildingDust.MayLeaveOut(__instance, time);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SmokePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Dust, ex);
        }

        if (!make)
        {
            // the game takes a fire without new smoke for blocked and puts it out
            ___m_lastSpawnTime = time;
        }

        if (RuleLog.Due("SmokePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmokePatch", RuleLog.DetailSeconds, $"SmokePatch: {__instance.name}, returns {make}");
        }

        return make;
    }
}
