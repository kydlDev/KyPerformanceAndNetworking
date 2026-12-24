// HalfPlacedZonePatch.cs - An error in a new zone does not place everything twice (FIX-10).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An error in a new zone does not place everything twice (FIX-10).</summary>
[HarmonyPatch(typeof(ZoneSystem), "SpawnZone")]
internal static class HalfPlacedZonePatch
{
    internal static void Prefix(ZoneSystem __instance, Vector2s zoneID, ZoneSystem.SpawnMode mode,
        out (uint First, UnityEngine.Random.State Luck, bool HadPlace)? __state)
    {
        __state = HalfPlacedZone.Remember(__instance, zoneID, mode);
        if (RuleLog.Due("HalfPlacedZonePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HalfPlacedZonePatch", RuleLog.DetailSeconds,
                $"HalfPlacedZonePatch: {zoneID.x}/{zoneID.y}, new={__state.HasValue}");
        }
    }

    internal static Exception Finalizer(ZoneSystem __instance, Vector2s zoneID, ZoneSystem.SpawnMode mode,
        ref GameObject root, ref bool __result, Exception __exception,
        (uint First, UnityEngine.Random.State Luck, bool HadPlace)? __state)
    {
        bool ours = __exception != null && __state.HasValue;
        if (ours)
        {
            __result = HalfPlacedZone.Settle(__instance, zoneID, mode, ref root, __state.Value, __exception);
        }

        FixesFeature.Zones.Counter.Count(ours);
        if (RuleLog.Due("HalfPlacedZonePatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HalfPlacedZonePatch.Finalizer", RuleLog.DetailSeconds,
                $"HalfPlacedZonePatch.Finalizer: repaired={ours}, result={__result}");
        }

        return ours ? null : __exception;
    }
}
