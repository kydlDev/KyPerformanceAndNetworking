// LandBeforePlacesPatch.cs - Land that is not finished is finished before the next one begins (STR-32).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Land that is not finished is finished before the next one begins (STR-32).</summary>
[HarmonyPatch(typeof(ZoneSystem), "PlaceLocations")]
internal static class LandBeforePlacesPatch
{
    [HarmonyPriority(Priority.First)]
    internal static void Prefix()
    {
        NewLand.Finish("the next land begins");
        if (RuleLog.Due("LandBeforePlacesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LandBeforePlacesPatch", RuleLog.DetailSeconds, $"LandBeforePlacesPatch: " +
                                                                          $"{nameof(ZoneSystem)}.PlaceLocations");
        }
    }
}
