// WaterCopyPatch.cs - The material of the water of a zone goes away together with it (SAV-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The material of the water of a zone goes away together with it (SAV-10).</summary>
[HarmonyPatch(typeof(WaterVolume), "SetupMaterial")]
internal static class WaterCopyPatch
{
    // the game has just made the copy by asking for the material
    internal static void Postfix(WaterVolume __instance)
    {
        try
        {
            CopyKeeper.Keep(__instance.gameObject, __instance.m_waterSurface.sharedMaterial);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"WaterCopyPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MemoryFeature.Copies, ex);
        }

        if (RuleLog.Due("WaterCopyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaterCopyPatch", RuleLog.DetailSeconds, $"WaterCopyPatch: {__instance.name}");
        }
    }
}
