// LooksSetPatch.cs - All waiting looks were set: nobody waits any more (SIM-37).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>All waiting looks were set: nobody waits any more (SIM-37).</summary>
[HarmonyPatch(typeof(MaterialMan), "Update")]
internal static class LooksSetPatch
{
    internal static void Postfix(MaterialMan __instance)
    {
        WaitingLooks.Done(__instance);
        if (RuleLog.Due("LooksSetPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LooksSetPatch", RuleLog.DetailSeconds, $"LooksSetPatch: frame {Time.frameCount}");
        }
    }
}
