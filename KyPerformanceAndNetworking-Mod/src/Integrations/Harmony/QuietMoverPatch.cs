// QuietMoverPatch.cs - A thing that only trembles or floats is told to the others less often (NET-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A thing that only trembles or floats is told to the others less often (NET-07).</summary>
[HarmonyPatch(typeof(ZSyncTransform), nameof(ZSyncTransform.CustomLateUpdate))]
internal static class QuietMoverPatch
{
    internal static bool Prefix(ZSyncTransform __instance, ZNetView ___m_nview, Rigidbody ___m_body, bool ___m_wasOwner)
    {
        bool run = true;
        try
        {
            run = QuietMovers.Tells(__instance, ___m_nview, ___m_body, ___m_wasOwner);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"QuietMoverPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Movers, ex);
        }

        if (RuleLog.Due("QuietMoverPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("QuietMoverPatch", RuleLog.DetailSeconds, $"QuietMoverPatch: the game's method runs={run}, " +
                                                                    $"frame {Time.frameCount}");
        }

        return run;
    }
}
