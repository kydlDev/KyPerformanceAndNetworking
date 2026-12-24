// SaplingLightPatch.cs - A glowing sapling lights up nothing around it (OPT-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A glowing sapling lights up nothing around it (OPT-07).</summary>
[HarmonyPatch(typeof(Plant), "Awake")]
internal static class SaplingLightPatch
{
    internal static void Postfix(Plant __instance)
    {
        try
        {
            PlantLights.Darken(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SaplingLightPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Glow, ex);
        }
    }
}
