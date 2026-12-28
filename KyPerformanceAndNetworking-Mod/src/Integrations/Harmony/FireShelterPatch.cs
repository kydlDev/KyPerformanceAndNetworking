// FireShelterPatch.cs - Rain does not put out a fire whose roof is only a mesh now (REN-36).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Rain does not put out a fire whose roof is only a mesh now (REN-36). It keeps the state it has.</summary>
[HarmonyPatch(typeof(Fireplace), "CheckWet")]
internal static class FireShelterPatch
{
    internal static bool Prefix(Fireplace __instance)
    {
        bool run = true;
        try
        {
            run = !HeldBlocks.IsBeside(__instance.transform.position);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"FireShelterPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(DrawingFeature.FarMeshes, ex);
        }

        if (RuleLog.Due("FireShelterPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FireShelterPatch", RuleLog.DetailSeconds, $"FireShelterPatch: returns {run}");
        }

        return run;
    }
}
