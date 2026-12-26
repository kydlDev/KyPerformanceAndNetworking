// PlaceReportPatch.cs - After a portal the server hears at once where the player is (NET-29).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>After a portal the server hears at once where the player is (NET-29).</summary>
[HarmonyPatch(typeof(ZNet), "SendPeriodicData")]
internal static class PlaceReportPatch
{
    internal static void Prefix(ZNet __instance, float dt, ref float ___m_periodicSendTimer,
        Vector3 ___m_referencePosition)
    {
        try
        {
            if (!__instance.IsServer())
            {
                ___m_periodicSendTimer = PlaceReport.Clock(___m_periodicSendTimer, dt, ___m_referencePosition);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PlaceReportPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Place, ex);
        }

        if (RuleLog.Due("PlaceReportPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlaceReportPatch", RuleLog.DetailSeconds, $"PlaceReportPatch: step={dt:0.000}s");
        }
    }
}
