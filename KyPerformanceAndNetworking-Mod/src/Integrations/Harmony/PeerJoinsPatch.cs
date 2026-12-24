// PeerJoinsPatch.cs - A connection is accepted: say what this side can do (NET-22).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A connection is accepted: say what this side can do (NET-22).</summary>
[HarmonyPatch(typeof(ZRoutedRpc), nameof(ZRoutedRpc.AddPeer))]
internal static class PeerJoinsPatch
{
    internal static void Postfix(ZNetPeer peer)
    {
        try
        {
            Talk.Joined(peer);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PeerJoinsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Agreements, ex);
        }

        ModLog.Verbose($"PeerJoinsPatch: {peer.m_playerName}");
    }
}
