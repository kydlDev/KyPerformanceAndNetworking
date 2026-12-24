// SendListPatch.cs - The game collects the records for one player (NET-06).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The game collects the records for one player (NET-06).</summary>
[HarmonyPatch(typeof(ZDOMan), "CreateSyncList")]
internal static class SendListPatch
{
    internal static void Prefix(ZDOMan.ZDOPeer peer)
    {
        SendList.Begin(peer);

        if (RuleLog.Due("SendListPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendListPatch.Prefix", RuleLog.DetailSeconds, $"SendListPatch.Prefix: {peer.m_peer.m_uid}");
        }
    }

    // also after an error in the game's method
    internal static void Finalizer()
    {
        SendList.End();

        if (RuleLog.Due("SendListPatch.Finalizer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendListPatch.Finalizer", RuleLog.DetailSeconds, $"SendListPatch.Finalizer: at " +
                                                                            $"{Time.unscaledTime:0.0}s");
        }
    }
}
