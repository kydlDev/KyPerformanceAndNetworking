// BroadcastPatch.cs - The server passes a message about one object only on to players near it (NET-14).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server passes a message about one object only on to players near it (NET-14).</summary>
[HarmonyPatch(typeof(ZRoutedRpc), "RouteRPC")]
internal static class BroadcastPatch
{
    /// <summary>A message to other PCs is about to leave. Read it, do not change it.</summary>
    internal static Action<ZRoutedRpc.RoutedRPCData> Leaves { get; set; }

    internal static bool Prefix(ZRoutedRpc __instance, ZRoutedRpc.RoutedRPCData rpcData)
    {
        bool run;
        try
        {
            Leaves?.Invoke(rpcData);
            run = !Broadcasts.TryPass(__instance, rpcData);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"BroadcastPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(ConnectionUnits.Broadcast, ex);
            run = !LifecycleRules.IsAttached(ConnectionUnits.Broadcast.State);
        }

        if (RuleLog.Due("BroadcastPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BroadcastPatch", RuleLog.DetailSeconds, $"BroadcastPatch: the game's method runs={run}");
        }

        return run;
    }
}
