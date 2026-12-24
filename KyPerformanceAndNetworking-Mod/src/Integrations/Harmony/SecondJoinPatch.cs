// SecondJoinPatch.cs - Who has joined cannot join again under another name (NET-19).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Who has joined cannot join again under another name (NET-19). A second join message on the same connection would
///     replace the player's number and name. An honest game sends one.
/// </summary>
[HarmonyPatch(typeof(ZNet), "RPC_PeerInfo")]
internal static class SecondJoinPatch
{
    internal static bool Prefix(ZNet __instance, ZRpc rpc)
    {
        ZNetPeer peer = __instance.GetPeers().Find(one => one.m_rpc == rpc);
        bool first = !__instance.IsServer() || peer == null || peer.m_uid == 0L;
        if (!first)
        {
            ModLog.Warn($"{peer.m_playerName} sent a second join message, it is ignored");
        }

        NetworkingFeature.Doors.Counter.Count(!first);
        ModLog.Verbose($"SecondJoinPatch: first={first}");
        return first;
    }
}
