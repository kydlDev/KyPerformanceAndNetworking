// MissingEffectPatch.cs - An effect that is missing does not stop the action it belongs to (FIX-09).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.MassActions.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     An effect that is missing does not stop the action it belongs to (FIX-09). Mods leave such empty entries behind;
///     the game stops with an error in the middle of a hit, a craft or a death.
/// </summary>
[HarmonyPatch(typeof(EffectList), nameof(EffectList.Create))]
internal static class MissingEffectPatch
{
    internal static bool Prefix(EffectList __instance, Transform baseParent,
        ref GameObject[] __result)
    {
        // the limit for very many actions in one moment (EXT-02) shares this method
        bool shows = MassActions.MayShow();
        __result = shows ? __result : Array.Empty<GameObject>();
        int missing = 0;
        foreach (EffectList.EffectData entry in __instance.m_effectPrefabs)
        {
            if (entry.m_enabled && entry.m_prefab == null)
            {
                entry.m_enabled = false;
                missing++;
            }
        }

        if (missing > 0)
        {
            string of = baseParent != null ? baseParent.name : "an object without a name";
            OneWarning.Say($"Effect of {of}", $"{missing} empty entry(s) left out, a mod may have forgotten them");
        }

        FixesFeature.Effects.Counter.Count(missing > 0);
        if (RuleLog.Due("MissingEffectPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MissingEffectPatch", RuleLog.DetailSeconds, $"MissingEffectPatch: missing={missing}, " +
                                                                       $"returns {shows}");
        }

        return shows;
    }
}
