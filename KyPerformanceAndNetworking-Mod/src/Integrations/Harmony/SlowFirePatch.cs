// SlowFirePatch.cs - A burning fire stores its fuel every half minute (NET-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A burning fire stores its fuel every half minute (NET-07).</summary>
[HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
internal static class SlowFirePatch
{
    internal static bool Prefix(Fireplace __instance, ZNetView ___m_nview)
    {
        bool run = true;
        try
        {
            run = SlowFires.Stores(__instance, ___m_nview);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SlowFirePatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Fires, ex);
        }

        if (RuleLog.Due("SlowFirePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowFirePatch", RuleLog.DetailSeconds, $"SlowFirePatch: the game's method runs={run}, " +
                                                                  $"frame {Time.frameCount}");
        }

        return run;
    }
}
