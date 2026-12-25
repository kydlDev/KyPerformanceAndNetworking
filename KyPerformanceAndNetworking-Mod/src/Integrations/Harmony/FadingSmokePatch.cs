// FadingSmokePatch.cs - With much smoke a fading puff is only a picture and pushes nothing any more (SIM-28).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     With much smoke a fading puff is only a picture and pushes nothing any more (SIM-28). It fades where it is, so
///     it does not rise through a roof.
/// </summary>
[HarmonyPatch(typeof(Smoke), nameof(Smoke.StartFadeOut))]
internal static class FadingSmokePatch
{
    internal static void Postfix(Smoke __instance, Rigidbody ___m_body)
    {
        bool solid = ___m_body == null || SmokeLimit.StaysSolid(Smoke.Instances.Count);
        if (!solid)
        {
            ___m_body.isKinematic = true;
            ___m_body.detectCollisions = false;
        }

        AmbienceFeature.SmokeBodies.Counter.Count(solid);
        if (RuleLog.Due("FadingSmokePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FadingSmokePatch", RuleLog.DetailSeconds, $"FadingSmokePatch: {__instance.name}, stays " +
                                                                     $"solid={solid}");
        }
    }
}
