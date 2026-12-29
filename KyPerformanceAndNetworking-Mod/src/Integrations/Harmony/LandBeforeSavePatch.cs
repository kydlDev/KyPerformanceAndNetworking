// LandBeforeSavePatch.cs - Land that is not finished is finished before the world is saved (STR-32).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Land that is not finished is finished before the world is saved (STR-32).</summary>
[HarmonyPatch(typeof(ZNet), "SaveWorld")]
internal static class LandBeforeSavePatch
{
    [HarmonyPriority(Priority.First)]
    internal static void Prefix()
    {
        NewLand.Finish("the world is saved");
        if (RuleLog.Due("LandBeforeSavePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LandBeforeSavePatch", RuleLog.DetailSeconds, $"LandBeforeSavePatch: " +
                                                                        $"{nameof(ZNet)}.SaveWorld");
        }
    }
}
