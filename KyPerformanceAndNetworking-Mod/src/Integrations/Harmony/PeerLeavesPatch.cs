// PeerLeavesPatch.cs - A connection ended: what the other side could do is forgotten (NET-22).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A connection ended: what the other side could do is forgotten (NET-22).</summary>
[HarmonyPatch(typeof(ZRoutedRpc), nameof(ZRoutedRpc.RemovePeer))]
internal static class PeerLeavesPatch
{
    internal static void Postfix(ZNetPeer peer)
    {
        Talk.Left(peer);
        ModLog.Verbose($"PeerLeavesPatch: {peer.m_playerName}");
    }
}
