// SlowBeehivePatch.cs - A beehive writes its progress once a minute instead of every ten seconds (SIM-17).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Stations.Domain;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A beehive writes its progress once a minute instead of every ten seconds (SIM-17). Its record always says how
///     much was there at which time, so a visit that is left out changes nothing.
/// </summary>
[HarmonyPatch(typeof(Beehive), "GetTimeSinceLastUpdate")]
internal static class SlowBeehivePatch
{
    internal static bool Prefix(Beehive __instance, ZNetView ___m_nview, ref float __result)
    {
        ZDO record = ___m_nview.GetZDO();
        bool waits = VisitRules.MayWait(IdleTimes.Since(record, ZDOVars.s_lastTime),
            record.GetFloat(ZDOVars.s_product), __instance.m_secPerUnit);
        __result = 0f;
        StationsFeature.Collectors.Counter.Count(waits);
        if (RuleLog.Due("SlowBeehivePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowBeehivePatch", RuleLog.DetailSeconds, $"SlowBeehivePatch: {__instance.name}, returns " +
                                                                     $"{!waits}");
        }

        return !waits;
    }
}
