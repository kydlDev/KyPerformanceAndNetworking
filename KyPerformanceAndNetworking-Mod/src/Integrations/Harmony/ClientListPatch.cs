// ClientListPatch.cs - A player's PC collects its changes for the server (NET-41).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A player's PC collects its changes for the server (NET-41).</summary>
[HarmonyPatch(typeof(ZDOMan), "CreateSyncList")]
internal static class ClientListPatch
{
    internal static bool Prefix(ZDOMan __instance, ZDOMan.ZDOPeer peer, List<ZDO> toSync)
    {
        bool run = true;
        try
        {
            run = !ClientList.TryFill(__instance, peer, toSync);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ClientListPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            toSync.Clear();
            FeatureBook.Fail(NetworkingFeature.OwnChanges, ex);
        }

        if (RuleLog.Due("ClientListPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClientListPatch", RuleLog.DetailSeconds, $"ClientListPatch: the game's method runs={run}");
        }

        return run;
    }
}
