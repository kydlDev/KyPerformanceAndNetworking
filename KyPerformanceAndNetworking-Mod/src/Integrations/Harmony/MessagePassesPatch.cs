// MessagePassesPatch.cs - The server brings a message to the owner of now, not to the one the sender knew (OWN-06).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server brings a message to the owner of now, not to the one the sender knew (OWN-06).</summary>
[HarmonyPatch(typeof(ZRoutedRpc), "RPC_RoutedRPC")]
internal static class MessagePassesPatch
{
    internal static bool Prefix(ZPackage pkg)
    {
        bool run = true;
        try
        {
            run = !ZNet.instance.IsServer() || !Delivery.Passes(pkg);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MessagePassesPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Delivery, ex);
        }

        if (RuleLog.Due("MessagePassesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MessagePassesPatch", RuleLog.DetailSeconds, $"MessagePassesPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }
}
