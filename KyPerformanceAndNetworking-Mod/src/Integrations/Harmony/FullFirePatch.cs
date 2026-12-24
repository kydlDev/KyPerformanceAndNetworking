// FullFirePatch.cs - Fuel that a full fire cannot take falls to the ground (OWN-07).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Fuel that a full fire cannot take falls to the ground (OWN-07).</summary>
[HarmonyPatch(typeof(Fireplace), "RPC_AddFuel")]
internal static class FullFirePatch
{
    internal static void Prefix(Fireplace __instance, ZNetView ___m_nview)
    {
        bool full = ___m_nview.IsOwner() && IsFull(__instance, ___m_nview.GetZDO());
        if (full)
        {
            LostItems.Drop(__instance.m_fuelItem.gameObject, __instance.transform.position);
        }

        NetworkingFeature.Stations.Counter.Count(full);
        ModLog.Verbose($"FullFirePatch: {__instance.name}, full={full}");
    }

    private static bool IsFull(Fireplace station, ZDO record)
    {
        bool result = Mathf.CeilToInt(record.GetFloat(ZDOVars.s_fuel)) >= station.m_maxFuel;
        return RuleLog.Decision("FullFirePatch.IsFull", result);
    }
}
