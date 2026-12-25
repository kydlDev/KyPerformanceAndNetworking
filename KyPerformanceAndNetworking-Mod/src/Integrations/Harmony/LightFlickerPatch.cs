// LightFlickerPatch.cs - Lights out of the picture do not flicker, and far ones less often (REN-09).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A light whose reach is out of the picture does not flicker, and a far one less often (REN-09). The flicker
///     follows the clock, so it comes back in the right phase. Lights that come up or go out by themselves are left to
///     the game.
/// </summary>
[HarmonyPatch(typeof(LightFlicker), nameof(LightFlicker.CustomUpdate))]
internal static class LightFlickerPatch
{
    internal static bool Prefix(LightFlicker __instance, Light ___m_light, float ___m_time)
    {
        bool plain = ___m_light != null && __instance.m_ttl <= 0f && ___m_time > __instance.m_fadeInDuration;
        bool run = !plain || LightView.Reaches(__instance, ___m_light);
        if (RuleLog.Due("LightFlickerPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightFlickerPatch", RuleLog.DetailSeconds, $"LightFlickerPatch: {__instance.name}, " +
                                                                      $"plain={plain}, returns {run}");
        }

        return run;
    }
}
