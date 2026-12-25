// SmokeSeenPatch.cs - Only a share of the smoke is drawn, but all of it is there (REN-26).

using HarmonyLib;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Only a share of the smoke is drawn, but all of it is there (REN-26): every puff still rises, gathers under a
///     roof, puts fires out and hurts.
/// </summary>
[HarmonyPatch(typeof(Smoke), "Awake")]
internal static class SmokeSeenPatch
{
    private static long _puffs;

    internal static void Forget()
    {
        RuleLog.Verbose($"SmokeSeenPatch.Forget: {_puffs} puff(s)");
        _puffs = 0L;
    }

    internal static void Postfix(Smoke __instance, MeshRenderer ___m_mr)
    {
        bool drawn = SmokeShare.IsDrawn(_puffs, DrawingSettings.SmokePercent.Value);
        _puffs++;
        if (!drawn)
        {
            ___m_mr.enabled = false;
        }

        DrawingFeature.ThinSmoke.Counter.Count(drawn);
        if (RuleLog.Due("SmokeSeenPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmokeSeenPatch", RuleLog.DetailSeconds, $"SmokeSeenPatch: {__instance.name}, drawn={drawn}");
        }
    }
}
