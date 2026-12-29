// WarmthAppearsPatch.cs - A new area is only asked when somebody is inside (FIX-06).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A new area is only asked when somebody is inside (FIX-06).</summary>
[HarmonyPatch(typeof(EffectArea), "OnEnable")]
internal static class WarmthAppearsPatch
{
    internal static void Postfix(EffectArea __instance)
    {
        WarmthAreas.Appeared(__instance);
        if (RuleLog.Due("WarmthAppearsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthAppearsPatch", RuleLog.DetailSeconds, $"WarmthAppearsPatch: {__instance.name}");
        }
    }
}
