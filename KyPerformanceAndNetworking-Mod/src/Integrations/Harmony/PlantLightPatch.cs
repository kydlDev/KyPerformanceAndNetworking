// PlantLightPatch.cs - A glowing plant lights up nothing around it (OPT-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A glowing plant lights up nothing around it (OPT-07).</summary>
[HarmonyPatch(typeof(Pickable), "Awake")]
internal static class PlantLightPatch
{
    internal static void Postfix(Pickable __instance)
    {
        try
        {
            if (PlantLights.IsPlant(__instance))
            {
                PlantLights.Darken(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PlantLightPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Glow, ex);
        }
    }
}
