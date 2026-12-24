// JoinGracePatch.cs - The server gives a loading player more time before it ends a silent connection (NET-17).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The server gives a loading player more time before it ends a silent connection (NET-17). Nothing happens for
///     connections that were heard of a moment ago.
/// </summary>
[HarmonyPatch(typeof(ZRpc), "UpdatePing")]
internal static class JoinGracePatch
{
    // seconds of silence before anything is looked up
    private const float Suspicious = 20f;
    private static readonly JoinGrace<ZRpc> Grace = new();
    private static readonly SignsOfLife<ZRpc> Life = new();

    internal static void Forget()
    {
        ModLog.Verbose($"JoinGracePatch.Forget: held at {JoinGrace<ZRpc>.HeldAt:0}s");
        Grace.Clear();
        Life.Clear();
    }

    internal static void Prefix(ZRpc __instance, ref float ___m_timeSinceLastPing, int ___m_recvPackages)
    {
        if (___m_timeSinceLastPing >= Suspicious)
        {
            // any data is a sign of life, not only the one the game waits for
            ___m_timeSinceLastPing = Life.Heard(__instance, ___m_recvPackages)
                ? 0f
                : Counted(__instance, ___m_timeSinceLastPing);
            if (RuleLog.Due("JoinGracePatch", RuleLog.StatusSeconds))
            {
                RuleLog.Every("JoinGracePatch", RuleLog.StatusSeconds,
                    $"JoinGracePatch: a connection is silent, counted as {___m_timeSinceLastPing:0}s");
            }
        }
    }

    // the silence that should count for this connection; the measured one when anything is unclear
    private static float Counted(ZRpc connection, float measured)
    {
        float counted = measured;
        try
        {
            ZNet net = ZNet.instance;
            ZNetPeer peer = net != null && net.IsServer() ? net.GetPeers().Find(p => p.m_rpc == connection) : null;
            if (peer != null)
            {
                counted = Grace.Silence(connection, !peer.m_characterID.IsNone(), measured, Time.realtimeSinceStartup);
                NetworkingFeature.Joining.Counter.Count(counted < measured);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"JoinGracePatch: the game's limit counts - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Joining, ex);
        }

        if (RuleLog.Due("JoinGracePatch.Counted", RuleLog.DetailSeconds))
        {
            RuleLog.Every("JoinGracePatch.Counted", RuleLog.DetailSeconds,
                $"JoinGracePatch.Counted: measured={measured:0}s -> {counted:0}s");
        }

        return counted;
    }
}
