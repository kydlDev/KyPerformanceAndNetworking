// RecordOrderPatch.cs - Every kind of thing gets its share of what is sent to a player (NET-05).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Every kind of thing gets its share of what is sent to a player (NET-05).</summary>
[HarmonyPatch(typeof(ZDOMan), "ServerSortSendZDOS")]
internal static class RecordOrderPatch
{
    internal static bool Prefix(ZDOMan __instance, List<ZDO> objects, Vector3 refPos, ZDOMan.ZDOPeer peer)
    {
        bool run;
        try
        {
            RecordOrder.Sort(__instance, objects, refPos, peer, peer.m_peer.m_characterID.IsNone());
            run = !LifecycleRules.IsAttached(NetworkingFeature.Order.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RecordOrderPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Order, ex);
            run = !LifecycleRules.IsAttached(NetworkingFeature.Order.State);
        }

        if (RuleLog.Due("RecordOrderPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordOrderPatch", RuleLog.DetailSeconds, $"RecordOrderPatch: the game's method runs={run}");
        }

        return run;
    }
}
