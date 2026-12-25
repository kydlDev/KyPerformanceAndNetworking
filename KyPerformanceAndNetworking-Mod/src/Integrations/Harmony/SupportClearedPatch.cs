// SupportClearedPatch.cs - The game forgets what holds a piece up, so do we (SIM-01).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The game forgets what holds a piece up, so do we (SIM-01).</summary>
[HarmonyPatch(typeof(WearNTear), "ClearCachedSupport")]
internal static class SupportClearedPatch
{
    internal static void Postfix(WearNTear __instance)
    {
        NeighbourSupport.Drop(__instance);
        SleepingPieces.Wake(__instance);
        if (RuleLog.Due("SupportClearedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SupportClearedPatch", RuleLog.DetailSeconds, $"SupportClearedPatch: {__instance.name}");
        }
    }
}
