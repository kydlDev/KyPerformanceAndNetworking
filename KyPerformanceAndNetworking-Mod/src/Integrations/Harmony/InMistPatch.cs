// InMistPatch.cs - Is a point inside the mist? Answered from the places read once (REN-11).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Is a point inside the mist? Answered from the places read once (REN-11).</summary>
[HarmonyPatch(typeof(Mister), nameof(Mister.InsideMister))]
internal static class InMistPatch
{
    internal static bool Prefix(Vector3 p, float radius, ref bool __result, out bool __state)
    {
        bool run = !MistPlaces.IsOpen;
        __state = false;
        if (!run)
        {
            __state = MistPlaces.InMist(p, radius);
            __result = __state;
            run = CheckMode.GameRunsToo(AmbienceFeature.Mist);
            AmbienceFeature.Mist.Counter.Count(!run);
        }

        return RuleLog.Decision("InMistPatch", run);
    }

    internal static void Postfix(bool __result, bool __state, bool __runOriginal)
    {
        bool compare = MistPlaces.IsOpen && CheckMode.CanCompare(AmbienceFeature.Mist, __runOriginal);
        if (compare)
        {
            AmbienceFeature.Mist.Compare(__result == __state, $"InMistPatch: ours={__state}, game={__result}");
        }

        if (RuleLog.Due("InMistPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("InMistPatch.Postfix", RuleLog.DetailSeconds, $"InMistPatch.Postfix: compares={compare}");
        }
    }
}
