// AreaReadyPatch.cs - A loading screen does not wait for ever for an object that cannot be created, nor for the last
// wall of a city (STR-18, STR-29).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A loading screen does not wait for ever for an object that cannot be created (STR-18), nor for the last wall of
///     a city (STR-29).
/// </summary>
[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.IsAreaReady))]
internal static class AreaReadyPatch
{
    internal static void Postfix(Vector3 point, ref bool __result)
    {
        Arrival.Notice(point);
        bool stands = __result || Arrival.NearIsThere(point);
        stands = stands && !Arrival.WaitsForServer(point) && !Arrival.WaitsForFloor(point);
        __result = stands || Arrival.GivesUp(point);
        if (RuleLog.Due("AreaReadyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AreaReadyPatch", RuleLog.DetailSeconds, $"AreaReadyPatch: {point}, returns {__result}");
        }
    }
}
