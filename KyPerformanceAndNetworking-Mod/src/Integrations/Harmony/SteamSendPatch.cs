// SteamSendPatch.cs - Waiting packets go to Steam without a copy in between (NET-11).

using System.Collections.Generic;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Waiting packets go to Steam without a copy in between (NET-11).</summary>
[HarmonyPatch(typeof(ZSteamSocket), "SendQueuedPackages")]
internal static class SteamSendPatch
{
    // what Steam does not take now stays in the list, as in the game
    internal static bool Prefix(ZSteamSocket __instance, Queue<byte[]> ___m_sendQueue, ref int ___m_totalSent)
    {
        int sent = ___m_sendQueue.Count > 0 ? SteamPost.Send(__instance, ___m_sendQueue) : 0;
        ___m_totalSent += sent;
        return RuleLog.Decision("SteamSendPatch", sent < 0);
    }
}
