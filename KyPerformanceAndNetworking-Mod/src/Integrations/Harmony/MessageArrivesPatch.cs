// MessageArrivesPatch.cs - A message that comes before the object does, or to a former owner, is not lost (OWN-06).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A message that comes before the object does, or to a former owner, is not lost (OWN-06).</summary>
[HarmonyPatch(typeof(ZRoutedRpc), "HandleRoutedRPC")]
internal static class MessageArrivesPatch
{
    internal static bool Prefix(ZRoutedRpc.RoutedRPCData data)
    {
        bool run = true;
        try
        {
            run = Delivery.Arrives(data);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MessageArrivesPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Delivery, ex);
        }

        if (RuleLog.Due("MessageArrivesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MessageArrivesPatch", RuleLog.DetailSeconds, $"MessageArrivesPatch: the game's method " +
                                                                        $"runs={run}");
        }

        return run;
    }
}
