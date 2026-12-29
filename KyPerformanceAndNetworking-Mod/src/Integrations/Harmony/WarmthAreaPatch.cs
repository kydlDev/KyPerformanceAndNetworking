// WarmthAreaPatch.cs - An area forgets creatures that do not exist any more, and leaves the list when it is empty
// (FIX-06).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     An area forgets creatures that do not exist any more (FIX-06). One that dies beside a fire never leaves its
///     warmth, so the game asks it in every step for ever.
/// </summary>
// kydl:read-only-observer - it only takes destroyed creatures off a list.
[HarmonyPatch(typeof(EffectArea), nameof(EffectArea.CustomFixedUpdate))]
internal static class WarmthAreaPatch
{
    internal static void Prefix(EffectArea __instance)
    {
        WarmthAreas.Asked(__instance);
        if (RuleLog.Due("WarmthAreaPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthAreaPatch", RuleLog.DetailSeconds, $"WarmthAreaPatch: {__instance.name}");
        }
    }
}
