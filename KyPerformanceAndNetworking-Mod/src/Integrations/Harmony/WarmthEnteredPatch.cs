// WarmthEnteredPatch.cs - An area is asked again as soon as somebody steps into it (FIX-06).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An area is asked again as soon as somebody steps into it (FIX-06).</summary>
[HarmonyPatch(typeof(EffectArea), "OnTriggerEnter")]
internal static class WarmthEnteredPatch
{
    internal static void Postfix(EffectArea __instance)
    {
        WarmthAreas.Entered(__instance);
        if (RuleLog.Due("WarmthEnteredPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthEnteredPatch", RuleLog.DetailSeconds, $"WarmthEnteredPatch: {__instance.name}");
        }
    }
}
