// MessageLeavesPatch.cs - A message for an owner who is not there yet, or does not know it yet, waits (OWN-06).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A message for an owner who is not there yet, or does not know it yet, waits (OWN-06).</summary>
[HarmonyPatch(typeof(ZNetView), nameof(ZNetView.InvokeRPC), typeof(string), typeof(object[]))]
internal static class MessageLeavesPatch
{
    internal static bool Prefix(ZNetView __instance, string method, object[] parameters)
    {
        bool run = true;
        try
        {
            run = !Delivery.Leaves(__instance, method, parameters);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MessageLeavesPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Delivery, ex);
        }

        if (RuleLog.Due("MessageLeavesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MessageLeavesPatch", RuleLog.DetailSeconds, $"MessageLeavesPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }
}
