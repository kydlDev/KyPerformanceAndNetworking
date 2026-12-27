// RiverAllowedPatch.cs - Whether a river can flow between two lakes is known already (STR-20).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Whether a river can flow between two lakes is known already (STR-20). The threads that calculate the answers
///     come through here too, so nothing is written to the log.
/// </summary>
[HarmonyPatch(typeof(WorldGenerator), "IsRiverAllowed")]
internal static class RiverAllowedPatch
{
    internal static bool Prefix(Vector2 p0, Vector2 p1, ref bool __result)
    {
        bool known = RiverSearch.TryAnswer(p0, p1, out bool allowed);
        if (known)
        {
            __result = allowed;
        }

        return !known;
    }
}
