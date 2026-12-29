// WaterOffPatch.cs - Water that is switched off lets go of everything that is in it (FIX-02).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Water that is switched off lets go of everything that is in it (FIX-02). The game does this only when the water
///     is destroyed, so somebody who stood in it counts as standing in water until he logs out.
/// </summary>
[HarmonyPatch(typeof(WaterVolume), "OnDisable")]
internal static class WaterOffPatch
{
    // what the game itself writes for "no water here"
    private const float NoWater = -10000f;

    internal static void Postfix(WaterVolume __instance, List<IWaterInteractable> ___m_inWater)
    {
        // when only the script is off, or the water is being destroyed, the game itself still counts right
        int inside = __instance.gameObject.activeInHierarchy ? 0 : ___m_inWater.Count;
        if (inside > 0)
        {
            LetGo(__instance, ___m_inWater);
        }

        CreatureFixes.Water.Counter.Count(inside > 0);
        ModLog.Verbose($"WaterOffPatch: {inside} thing(s) were in the water");
    }

    private static void LetGo(WaterVolume water, List<IWaterInteractable> inside)
    {
        ModLog.Verbose($"WaterOffPatch.LetGo: {inside.Count} thing(s)");
        foreach (IWaterInteractable thing in inside)
        {
            // a destroyed object is still in the list, but not there any more
            if (thing is Object body && body != null && thing.Decrement(LiquidType.Water) == 0)
            {
                thing.SetLiquidLevel(NoWater, LiquidType.Water, water);
            }
        }

        inside.Clear();
    }
}
