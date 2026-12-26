// CrossplayQuestionPatch.cs - Joining a server that is known to be on Steam does not wait for an answer (NET-34).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using NetworkingUtils;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Joining a server that is known to be on Steam does not wait for an answer (NET-34). The list of servers asks the
///     same question without joining; that is left alone.
/// </summary>
[HarmonyPatch(typeof(ZPlayFabMatchmaking), nameof(ZPlayFabMatchmaking.FindHostByIp))]
internal static class CrossplayQuestionPatch
{
    internal static bool Prefix(IPEndPoint hostIp, ZPlayFabMatchmakingFailedCallback failedAction, bool joinLobby)
    {
        bool run = true;
        try
        {
            run = !joinLobby || failedAction == null || !SteamServers.Skips(hostIp.ToString());
        }
        catch (Exception ex)
        {
            ModLog.Warn($"CrossplayQuestionPatch: asks as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.SteamJoins, ex);
        }

        if (!run)
        {
            // what the game hears for every server that is no crossplay one
            failedAction(ZPLayFabMatchmakingFailReason.None);
        }

        ModLog.Verbose($"CrossplayQuestionPatch: joins={joinLobby}, asks={run}");
        return run;
    }
}
