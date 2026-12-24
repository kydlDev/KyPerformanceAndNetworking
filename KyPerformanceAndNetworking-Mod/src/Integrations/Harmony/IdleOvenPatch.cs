// IdleOvenPatch.cs - An empty cooking station does not write its record every second (SIM-17).

using System.Linq;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Stations.Domain;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     An empty cooking station does not write its record every second (SIM-17). The game asks here for the time that
///     passed, only on the PC that takes care of the station.
/// </summary>
[HarmonyPatch(typeof(CookingStation), "GetDeltaTime")]
internal static class IdleOvenPatch
{
    internal static bool Prefix(CookingStation __instance, ZNetView ___m_nview, ref float __result)
    {
        ZDO record = ___m_nview.GetZDO();
        bool idle = IsIdle(__instance, record);
        if (idle)
        {
            IdleTimes.Note(record);
        }
        else
        {
            IdleTimes.End(record);
        }

        bool rests = VisitRules.Rests(IdleTimes.Since(record, ZDOVars.s_startTime), idle, false);
        __result = 0f;
        StationsFeature.Ovens.Counter.Count(rests);
        if (RuleLog.Due("IdleOvenPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleOvenPatch", RuleLog.DetailSeconds, $"IdleOvenPatch: {__instance.name}, idle={idle}, " +
                                                                  $"returns {!rests}");
        }

        return !rests;
    }

    // some burn their fuel also while they are empty
    private static bool IsIdle(CookingStation station, ZDO record)
    {
        bool burns = station.m_useFuel && station.m_useFueldWhileEmpty && record.GetFloat(ZDOVars.s_fuel) > 0f;
        bool idle = !burns && Enumerable.Range(0, station.m_slots.Length)
            .All(slot => record.GetString(SlotNames.Of(slot)).Length == 0);
        if (RuleLog.Due("IdleOvenPatch.IsIdle", RuleLog.DetailSeconds))
        {
            RuleLog.Every("IdleOvenPatch.IsIdle", RuleLog.DetailSeconds, $"IdleOvenPatch.IsIdle: burns={burns}, " +
                                                                         $"returns {idle}");
        }

        return idle;
    }
}
