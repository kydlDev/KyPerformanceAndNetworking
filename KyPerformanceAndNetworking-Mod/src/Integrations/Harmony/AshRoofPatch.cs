// AshRoofPatch.cs - Looks for a roof against ash only when something changed (SIM-03).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Looks for a roof against ash only when something changed (SIM-03).</summary>
[HarmonyPatch(typeof(WearNTear), "HaveAshRoof")]
internal static class AshRoofPatch
{
    internal static bool Prefix(WearNTear __instance, ref bool __result, out bool __state)
    {
        __state = OpenSky.Ash.IsStillOpen(__instance);
        bool look = !__state || CheckMode.GameRunsToo(BuildingsFeature.Roofs);
        __result = false;
        if (RuleLog.Due("AshRoofPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AshRoofPatch", RuleLog.DetailSeconds, $"AshRoofPatch: {__instance.name}, looks={look}");
        }

        return look;
    }

    internal static void Postfix(WearNTear __instance, bool __result, bool __runOriginal, bool __state,
        GameObject ___m_ashroof)
    {
        // a tree or a rock may be found up to half a minute late, a building piece never
        if (__state && CheckMode.CanCompare(BuildingsFeature.Roofs, __runOriginal))
        {
            bool missed = __result && ___m_ashroof != null && ___m_ashroof.GetComponentInParent<WearNTear>() != null;
            BuildingsFeature.Roofs.Compare(!missed, $"{__instance.name} has a new roof that nobody told about");
        }

        if (__runOriginal)
        {
            OpenSky.Ash.Note(__instance, __result);
        }

        if (RuleLog.Due("AshRoofPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AshRoofPatch.Postfix", RuleLog.DetailSeconds, $"AshRoofPatch.Postfix: {__instance.name}, " +
                                                                         $"roof={__result}, looked={__runOriginal}");
        }
    }
}
