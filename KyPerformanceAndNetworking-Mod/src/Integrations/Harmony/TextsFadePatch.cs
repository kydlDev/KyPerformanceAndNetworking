// TextsFadePatch.cs - Damage numbers that have faded go at once (SIM-23).

using System;
using System.Collections;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Damage numbers that have faded go at once (SIM-23).</summary>
[HarmonyPatch(typeof(DamageText), "UpdateWorldTexts")]
internal static class TextsFadePatch
{
    internal static void Postfix(IList ___m_worldTexts)
    {
        try
        {
            FloatingTexts.RemoveFaded(___m_worldTexts);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"TextsFadePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.Texts, ex);
        }

        if (RuleLog.Due("TextsFadePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TextsFadePatch", RuleLog.DetailSeconds, $"TextsFadePatch: {___m_worldTexts.Count} text(s)");
        }
    }
}
