// BeehivePatch.cs - Only a few bees fly around a new or loaded beehive (OPT-08).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Only a few bees fly around a new or loaded beehive (OPT-08).</summary>
[HarmonyPatch(typeof(Beehive), "Awake")]
internal static class BeehivePatch
{
    internal static void Postfix(Beehive __instance)
    {
        try
        {
            HiveBees.Thin(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"BeehivePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Bees, ex);
        }
    }
}
