// MessageRoundPatch.cs - Once a frame: can a waiting message go on now? (OWN-06)

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Once a frame: can a waiting message go on now (OWN-06)?</summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.Update))]
internal static class MessageRoundPatch
{
    internal static void Postfix(float dt)
    {
        try
        {
            Delivery.Round();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MessageRoundPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Delivery, ex);
        }

        if (RuleLog.Due("MessageRoundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MessageRoundPatch", RuleLog.DetailSeconds, $"MessageRoundPatch: frame={dt:0.000}s");
        }
    }
}
