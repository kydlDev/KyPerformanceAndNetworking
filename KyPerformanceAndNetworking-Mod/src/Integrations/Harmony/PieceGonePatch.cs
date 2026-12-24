// PieceGonePatch.cs - A piece goes away: its block of far buildings is taken apart (REN-02).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A piece goes away: its block of far buildings is taken apart (REN-02).</summary>
[HarmonyPatch(typeof(WearNTear), "OnDestroy")]
internal static class PieceGonePatch
{
    internal static void Prefix(WearNTear __instance)
    {
        try
        {
            FarBuildings.Gone(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PieceGonePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(DrawingFeature.Far, ex);
        }

        if (RuleLog.Due("PieceGonePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceGonePatch", RuleLog.DetailSeconds, $"PieceGonePatch: {__instance.name}");
        }
    }
}
