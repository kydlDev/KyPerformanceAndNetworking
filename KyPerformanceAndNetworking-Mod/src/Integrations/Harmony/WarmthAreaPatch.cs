// WarmthAreaPatch.cs - An area forgets creatures that do not exist any more (FIX-06).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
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
    internal static void Prefix(EffectArea __instance, List<Character> ___m_collidedWithCharacter)
    {
        int gone = ___m_collidedWithCharacter.Count == 0
            ? 0
            : ___m_collidedWithCharacter.RemoveAll(creature => creature == null);
        FixesFeature.Warmth.Counter.Count(gone > 0);
        if (RuleLog.Due("WarmthAreaPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WarmthAreaPatch", RuleLog.DetailSeconds, $"WarmthAreaPatch: {__instance.name}, gone={gone}");
        }
    }
}
