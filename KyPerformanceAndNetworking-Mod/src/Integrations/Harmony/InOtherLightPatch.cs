// InOtherLightPatch.cs - Is a point inside a wisp light? Answered from the places read once (REN-11).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Is a point inside a wisp light? Answered from the places read once (REN-11).</summary>
[HarmonyPatch(typeof(ParticleMist), "IsInsideOtherDemister")]
internal static class InOtherLightPatch
{
    internal static bool Prefix(Vector3 p, float radius, Demister ignore, ref bool __result, out bool __state)
    {
        bool run = !MistPlaces.IsOpen;
        __state = false;
        if (!run)
        {
            __state = MistPlaces.InOtherLight(p, radius, ignore);
            __result = __state;
            run = CheckMode.GameRunsToo(AmbienceFeature.Mist);
            AmbienceFeature.Mist.Counter.Count(!run);
        }

        return RuleLog.Decision("InOtherLightPatch", run);
    }

    internal static void Postfix(bool __result, bool __state, bool __runOriginal)
    {
        bool compare = MistPlaces.IsOpen && CheckMode.CanCompare(AmbienceFeature.Mist, __runOriginal);
        if (compare)
        {
            AmbienceFeature.Mist.Compare(__result == __state, $"InOtherLightPatch: ours={__state}, game={__result}");
        }

        if (RuleLog.Due("InOtherLightPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("InOtherLightPatch.Postfix", RuleLog.DetailSeconds, $"InOtherLightPatch.Postfix: " +
                                                                              $"compares={compare}");
        }
    }
}
