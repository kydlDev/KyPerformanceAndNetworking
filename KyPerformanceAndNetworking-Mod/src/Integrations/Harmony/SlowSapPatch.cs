// SlowSapPatch.cs - A sap collector writes its progress once a minute instead of every five seconds (SIM-17).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Stations.Domain;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A sap collector writes its progress once a minute instead of every five seconds (SIM-17). Its record always says
///     how much was there at which time, so a visit that is left out changes nothing.
/// </summary>
[HarmonyPatch(typeof(SapCollector), "GetTimeSinceLastUpdate")]
internal static class SlowSapPatch
{
    internal static bool Prefix(SapCollector __instance, ZNetView ___m_nview, ref float __result,
        ResourceRoot ___m_root)
    {
        ZDO record = ___m_nview.GetZDO();
        bool waits = VisitRules.MayWait(IdleTimes.Since(record, ZDOVars.s_lastTime),
                         record.GetFloat(ZDOVars.s_product), __instance.m_secPerUnit) &&
                     ___m_root != null && ___m_root.CanDrain(1f) &&
                     record.GetInt(ZDOVars.s_level) < __instance.m_maxLevel;
        __result = 0f;
        StationsFeature.Collectors.Counter.Count(waits);
        if (RuleLog.Due("SlowSapPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowSapPatch", RuleLog.DetailSeconds, $"SlowSapPatch: {__instance.name}, returns {!waits}");
        }

        return !waits;
    }
}
