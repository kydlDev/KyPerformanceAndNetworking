// InOtherMistPatch.cs - Is a point inside the mist of another source? Answered from the places read once (REN-11).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Is a point inside the mist of another source? Answered from the places read once (REN-11).</summary>
[HarmonyPatch(typeof(Mister), nameof(Mister.IsInsideOtherMister))]
internal static class InOtherMistPatch
{
    internal static bool Prefix(Vector3 p, Mister ignore, ref bool __result, out bool __state)
    {
        bool run = !MistPlaces.IsOpen;
        __state = false;
        if (!run)
        {
            __state = MistPlaces.InOtherMist(p, ignore);
            __result = __state;
            run = CheckMode.GameRunsToo(AmbienceFeature.Mist);
            AmbienceFeature.Mist.Counter.Count(!run);
        }

        return RuleLog.Decision("InOtherMistPatch", run);
    }

    internal static void Postfix(bool __result, bool __state, bool __runOriginal)
    {
        bool compare = MistPlaces.IsOpen && CheckMode.CanCompare(AmbienceFeature.Mist, __runOriginal);
        if (compare)
        {
            AmbienceFeature.Mist.Compare(__result == __state, $"InOtherMistPatch: ours={__state}, game={__result}");
        }

        if (RuleLog.Due("InOtherMistPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("InOtherMistPatch.Postfix", RuleLog.DetailSeconds, $"InOtherMistPatch.Postfix: " +
                                                                             $"compares={compare}");
        }
    }
}
