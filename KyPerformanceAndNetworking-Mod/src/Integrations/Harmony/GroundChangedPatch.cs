// GroundChangedPatch.cs - Ground was built again, so pieces on it must be checked again (SIM-01).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Ground was built again, so pieces on it must be checked again (SIM-01).</summary>
[HarmonyPatch(typeof(Heightmap), "Regenerate")]
internal static class GroundChangedPatch
{
    internal static void Postfix(Heightmap __instance)
    {
        GroundSupport.GroundChanged(__instance);

        if (RuleLog.Due("GroundChangedPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundChangedPatch.Postfix", RuleLog.DetailSeconds, $"GroundChangedPatch.Postfix: " +
                                                                               $"{__instance.transform.position}");
        }
    }
}
