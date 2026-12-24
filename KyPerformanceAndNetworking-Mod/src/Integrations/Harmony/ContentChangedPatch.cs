// ContentChangedPatch.cs - A chest whose content was changed by hand is read again next time (SIM-18).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A chest whose content was changed by hand is read again next time (SIM-18).</summary>
[HarmonyPatch(typeof(Container), "OnContainerChanged")]
internal static class ContentChangedPatch
{
    internal static void Prefix(Container __instance)
    {
        ContentMemory.Changed(__instance);

        if (RuleLog.Due("ContentChangedPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ContentChangedPatch.Prefix", RuleLog.DetailSeconds, $"ContentChangedPatch.Prefix: " +
                                                                               $"{__instance.name}");
        }
    }
}
