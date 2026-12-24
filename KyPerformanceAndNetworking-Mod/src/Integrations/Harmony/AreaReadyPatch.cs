// AreaReadyPatch.cs - A loading screen does not wait for ever for an object that cannot be created (STR-18).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A loading screen does not wait for ever for an object that cannot be created (STR-18).</summary>
[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.IsAreaReady))]
internal static class AreaReadyPatch
{
    internal static void Postfix(Vector3 point, ref bool __result)
    {
        __result = __result || Arrival.GivesUp(point);
        if (RuleLog.Due("AreaReadyPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AreaReadyPatch", RuleLog.DetailSeconds, $"AreaReadyPatch: {point}, returns {__result}");
        }
    }
}
