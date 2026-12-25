// PieceFallsPatch.cs - A building piece goes away: the pieces around it are checked again (SIM-27).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A building piece goes away: the pieces around it are checked again (SIM-27).</summary>
[HarmonyPatch(typeof(WearNTear), "OnDestroy")]
internal static class PieceFallsPatch
{
    internal static void Prefix(WearNTear __instance)
    {
        SleepingPieces.Gone(__instance);
        if (RuleLog.Due("PieceFallsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceFallsPatch", RuleLog.DetailSeconds, $"PieceFallsPatch: {__instance.name}");
        }
    }
}
