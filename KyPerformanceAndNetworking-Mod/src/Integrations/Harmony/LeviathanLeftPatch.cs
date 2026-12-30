// LeviathanLeftPatch.cs - A sinking rock writes no error while the player has no body (FIX-36).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The game counts a sinking leviathan or flametal spire for the player and does not look whether there is one:
///     dead, coming back or a server. Then the count is left out (FIX-36).
/// </summary>
[HarmonyPatch(typeof(Leviathan), "RPC_Left")]
internal static class LeviathanLeftPatch
{
    internal static bool Prefix()
    {
        bool here = Player.m_localPlayer != null;
        CreatureFixes.Sinking.Counter.Count(!here);
        return RuleLog.Decision("LeviathanLeftPatch.Prefix", here);
    }
}
