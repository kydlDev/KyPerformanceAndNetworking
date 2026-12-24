// LookUpPatch.cs - Looking straight up or down turns nobody to the north (FIX-17).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Looking straight up or down turns nobody to the north (FIX-17).</summary>
// kydl:read-only-observer - it answers with the direction somebody has already; the game does the turning.
[HarmonyPatch(typeof(Character), nameof(Character.SetLookDir))]
internal static class LookUpPatch
{
    internal static void Prefix(Character __instance, ref Vector3 dir)
    {
        dir = Facing.WithSide(dir, __instance);
        if (RuleLog.Due("LookUpPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LookUpPatch", RuleLog.DetailSeconds, $"LookUpPatch: {__instance.name} looks to {dir}");
        }
    }
}
