// SendListPatch.cs - The game collects the records for one player (NET-06).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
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

    internal static void Postfix(ZDOMan.ZDOPeer peer, List<ZDO> toSync)
    {
        try
        {
            SendList.Collected?.Invoke(peer, toSync);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SendListPatch: everything is sent at once - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(FarChangesFeature.Changes, ex);
        }

        if (RuleLog.Due("SendListPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendListPatch.Postfix", RuleLog.DetailSeconds, $"SendListPatch.Postfix: {toSync.Count} go");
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
