// PlantFirstLookPatch.cs - A plant that has just appeared is looked at at once (FIX-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A plant that has just appeared is looked at at once, so a grown one never shows as a seedling
/// (FIX-08).</summary>
[HarmonyPatch(typeof(Plant), "Start")]
internal static class PlantFirstLookPatch
{
    internal static void Postfix(Plant __instance, ref float ___m_updateTime)
    {
        ___m_updateTime = 0f;
        if (RuleLog.Due("PlantFirstLookPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlantFirstLookPatch", RuleLog.DetailSeconds, $"PlantFirstLookPatch: {__instance.name}");
        }
    }
}
