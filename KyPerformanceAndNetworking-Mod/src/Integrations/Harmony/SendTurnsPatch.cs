// SendTurnsPatch.cs - Every player is sent data at his own pace instead of one player per frame (NET-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Every player is sent data at his own pace instead of one player per frame (NET-01).</summary>
[HarmonyPatch(typeof(ZDOMan), "SendZDOToPeers2")]
internal static class SendTurnsPatch
{
    internal static bool Prefix(ZDOMan __instance)
    {
        bool run;
        try
        {
            SendTurns.Run(__instance);
            run = !LifecycleRules.IsAttached(NetworkingFeature.Sending.State);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SendTurnsPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Sending, ex);
            run = !LifecycleRules.IsAttached(NetworkingFeature.Sending.State);
        }

        if (RuleLog.Due("SendTurnsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SendTurnsPatch", RuleLog.DetailSeconds, $"SendTurnsPatch: the game's method runs={run}");
        }

        return run;
    }
}
