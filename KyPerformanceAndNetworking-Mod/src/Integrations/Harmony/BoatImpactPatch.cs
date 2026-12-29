// BoatImpactPatch.cs - A boat takes no damage from a jump of the wave clock (FIX-19).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A boat takes no damage from a jump of the wave clock (FIX-19). Real hard landings still hurt.</summary>
[HarmonyPatch(typeof(Ship), "UpdateWaterForce")]
internal static class BoatImpactPatch
{
    private static readonly WaveClock Clock = new();

    internal static void Forget()
    {
        ModLog.Verbose($"BoatImpactPatch.Forget: at {Time.time:0.0}s");
        Clock.Clear();
    }

    internal static bool Prefix(float depth, float time, ref float ___m_lastDepth)
    {
        WaveStep step = Clock.Take(Time.frameCount, time, ZNet.instance.GetWrappedDayTimeSeconds());
        if (step == WaveStep.Restart)
        {
            // the same depth twice is no speed
            ___m_lastDepth = depth;
        }

        CreatureFixes.Boats.Counter.Count(step != WaveStep.Measure);
        if (RuleLog.Due("BoatImpactPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BoatImpactPatch", RuleLog.DetailSeconds, $"BoatImpactPatch: {step}, depth={depth:0.00}");
        }

        return step != WaveStep.Wait;
    }
}
