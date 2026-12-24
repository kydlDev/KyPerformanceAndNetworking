// CatchUpLimitPatch.cs - Once a frame: may physics still catch up as far as the game wants? (SIM-25)

using HarmonyLib;
using KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;
using UnityEngine;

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
            RuleLog.Every("CatchUpLimitPatch.Postfix", RuleLog.DetailSeconds, $"CatchUpLimitPatch.Postfix: frame of " +
                                                                              $"{Time.unscaledDeltaTime * 1000f:0.0} " +
                                                                              $"ms");
        }
    }
}
