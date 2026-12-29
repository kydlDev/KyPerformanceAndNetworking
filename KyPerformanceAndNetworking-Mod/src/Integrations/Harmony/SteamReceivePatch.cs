// SteamReceivePatch.cs - Packets come from Steam with less garbage, and a flood over several frames (NET-11, NET-20).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Packets come from Steam with less garbage, and a flood over several frames (NET-11, NET-20).</summary>
[HarmonyPatch(typeof(ZSteamSocket), nameof(ZSteamSocket.Recv))]
internal static class SteamReceivePatch
{
    internal static bool Prefix(ZSteamSocket __instance, ref ZPackage __result, ref int ___m_totalRecv,
        ref bool ___m_gotData)
    {
        byte[] content = SteamPost.Receive(__instance);
        bool came = content != null;
        __result = came ? new ZPackage(content) : null;
        ___m_totalRecv += came ? content.Length : 0;
        ___m_gotData |= came;
        return RuleLog.Decision("SteamReceivePatch", came && __result == null);
    }
}
