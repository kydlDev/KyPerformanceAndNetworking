// LoadingHoldPatch.cs - A piece does not fall while the things that carry it are still loading (SIM-01).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A piece does not fall while the things that carry it are still loading (SIM-01).</summary>
[HarmonyPatch(typeof(WearNTear), "HaveSupport")]
internal static class LoadingHoldPatch
{
    internal static void Postfix(WearNTear __instance, float ___m_createTime, ref bool __result)
    {
        __result = __result || LoadingHold.Holds(__instance, ___m_createTime);
        if (RuleLog.Due("LoadingHoldPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LoadingHoldPatch", RuleLog.DetailSeconds, $"LoadingHoldPatch: {__instance.name}, returns " +
                                                                     $"{__result}");
        }
    }
}
