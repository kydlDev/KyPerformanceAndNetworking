// FastSailsPatch.cs - Sails pull stronger while the land ahead is ready (EXT-04).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Sails pull stronger while the land ahead is ready (EXT-04).</summary>
[HarmonyPatch(typeof(Ship), "GetSailForce")]
internal static class FastSailsPatch
{
    internal static void Postfix(Ship __instance, float dt, ref Vector3 __result)
    {
        __result = FastSails.Pull(__instance, __result, dt);
        RuleLog.Decision("FastSailsPatch", __result);
    }
}
