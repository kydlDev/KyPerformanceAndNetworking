// TextsLimitPatch.cs - With very many damage numbers no far ones are added (SIM-23).

using System;
using HarmonyLib;
using KydlCore.Common;
using System.Collections;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>With very many damage numbers no far ones are added (SIM-23).</summary>
[HarmonyPatch(typeof(DamageText), "AddInworldText")]
internal static class TextsLimitPatch
{
    internal static bool Prefix(DamageText __instance, float distance, IList ___m_worldTexts)
    {
        bool run = true;
        try
        {
            run = FloatingTexts.HasRoom(___m_worldTexts, distance, __instance.m_smallFontDistance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"TextsLimitPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.Texts, ex);
        }

        if (RuleLog.Due("TextsLimitPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TextsLimitPatch", RuleLog.DetailSeconds, $"TextsLimitPatch: returns {run}");
        }

        return run;
    }
}
