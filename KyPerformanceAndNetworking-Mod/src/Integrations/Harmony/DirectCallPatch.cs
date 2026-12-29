// DirectCallPatch.cs - The most frequent messages are handed on directly (NET-20).

using System.Collections;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The most frequent messages are handed on directly (NET-20).</summary>
[HarmonyPatch(typeof(ZRpc), "HandlePackage")]
internal static class DirectCallPatch
{
    // an error of the receiver goes on to the game, which writes it down as before
    internal static bool Prefix(ZRpc __instance, ZPackage package, IDictionary ___m_functions)
    {
        bool gameToo = !DirectCalls.Take(__instance, package, ___m_functions);
        return RuleLog.Decision("DirectCallPatch", gameToo);
    }
}
