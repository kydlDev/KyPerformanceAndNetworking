// RainRoofPatch.cs - Looks for a roof against rain only when something changed (SIM-03).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Looks for a roof against rain only when something changed (SIM-03).</summary>
[HarmonyPatch(typeof(WearNTear), "HaveRoof")]
internal static class RainRoofPatch
{
    internal static bool Prefix(WearNTear __instance, ref bool __result, out bool __state)
    {
        __state = OpenSky.Rain.IsStillOpen(__instance);
        bool look = !__state || CheckMode.GameRunsToo(BuildingsFeature.Roofs);
        __result = false;
        if (RuleLog.Due("RainRoofPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RainRoofPatch", RuleLog.DetailSeconds, $"RainRoofPatch: {__instance.name}, looks={look}");
        }

        return look;
    }

    internal static void Postfix(WearNTear __instance, bool __result, bool __runOriginal, bool __state,
        GameObject ___m_roof)
    {
        // a tree or a rock may be found up to half a minute late, a building piece never
        if (__state && CheckMode.CanCompare(BuildingsFeature.Roofs, __runOriginal))
        {
            bool missed = __result && ___m_roof != null && ___m_roof.GetComponentInParent<WearNTear>() != null;
            BuildingsFeature.Roofs.Compare(!missed, $"{__instance.name} has a new roof that nobody told about");
        }

        if (__runOriginal)
        {
            OpenSky.Rain.Note(__instance, __result);
        }

        if (RuleLog.Due("RainRoofPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RainRoofPatch.Postfix", RuleLog.DetailSeconds, $"RainRoofPatch.Postfix: " +
                                                                          $"{__instance.name}, roof={__result}, " +
                                                                          $"looked={__runOriginal}");
        }
    }
}
