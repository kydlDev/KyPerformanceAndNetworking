// FarGroundPatch.cs - Ground that was dug or raised is seen from afar (REN-19).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.FarView.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Ground that was dug or raised is seen from afar (REN-19).</summary>
[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class FarGroundPatch
{
    internal static void Postfix(Heightmap __instance, List<float> ___m_heights)
    {
        bool far = __instance.IsDistantLod && ZDOMan.instance != null;
        try
        {
            if (far)
            {
                FarGround.Add(__instance, ___m_heights);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"FarGroundPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FarGroundFeature.Ground, ex);
        }

        RuleLog.Decision("FarGroundPatch", far);
    }
}
