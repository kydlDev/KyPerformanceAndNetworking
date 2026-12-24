// GrassMadePatch.cs - Counts the patches of grass that were made (REN-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Counts the patches of grass that were made (REN-10).</summary>
[HarmonyPatch(typeof(ClutterSystem), "GenerateVegPatch")]
internal static class GrassMadePatch
{
    internal static void Postfix(object __result)
    {
        try
        {
            if (__result != null)
            {
                GrassTurns.Made();
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GrassMadePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.Grass, ex);
        }

        if (RuleLog.Due("GrassMadePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GrassMadePatch", RuleLog.DetailSeconds, $"GrassMadePatch: made={__result != null}");
        }
    }
}
