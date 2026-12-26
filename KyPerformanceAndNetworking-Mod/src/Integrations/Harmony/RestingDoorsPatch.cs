// RestingDoorsPatch.cs - The animation of a door that stands still is off (SIM-30).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The animation of a door that stands still is off (SIM-30).</summary>
[HarmonyPatch(typeof(Door), "UpdateState")]
internal static class RestingDoorsPatch
{
    internal static void Prefix(Door __instance)
    {
        RestingDoors.Before(__instance);
        if (RuleLog.Due("RestingDoorsPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingDoorsPatch.Prefix", RuleLog.DetailSeconds,
                $"RestingDoorsPatch.Prefix: {__instance.name}");
        }
    }

    internal static void Postfix(Door __instance)
    {
        RestingDoors.After(__instance);
        if (RuleLog.Due("RestingDoorsPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingDoorsPatch.Postfix", RuleLog.DetailSeconds,
                $"RestingDoorsPatch.Postfix: {__instance.name}");
        }
    }
}
