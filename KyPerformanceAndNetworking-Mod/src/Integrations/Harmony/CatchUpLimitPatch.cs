// CatchUpLimitPatch.cs - Once a frame: may physics still catch up as far as the game wants? (SIM-25)

using HarmonyLib;
using KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;
using UnityEngine;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Once a frame: may physics still catch up as far as the game wants (SIM-25)?</summary>
[HarmonyPatch(typeof(Game), "Update")]
internal static class CatchUpLimitPatch
{
    internal static void Postfix()
    {
        CatchUpLimit.Frame();

        if (RuleLog.Due("CatchUpLimitPatch.Postfix", RuleLog.DetailSeconds))
        {
            float frameMs = Time.unscaledDeltaTime * Units.MsPerSecond;
            RuleLog.Every("CatchUpLimitPatch.Postfix", RuleLog.DetailSeconds,
                $"CatchUpLimitPatch.Postfix: frame of {frameMs:0.0} ms");
        }
    }
}
