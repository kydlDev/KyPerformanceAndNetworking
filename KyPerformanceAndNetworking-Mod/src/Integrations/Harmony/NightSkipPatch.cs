// NightSkipPatch.cs - Sleeping takes 12 seconds on a slow server too (FIX-13).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Sleeping takes 12 seconds on a slow server too (FIX-13).</summary>
[HarmonyPatch(typeof(EnvMan), "UpdateTimeSkip")]
internal static class NightSkipPatch
{
    private static readonly RealTimeStep Step = new();

    internal static void Forget()
    {
        ModLog.Verbose($"NightSkipPatch.Forget: longest step {RealTimeStep.LongestSeconds:0.0}s");
        Step.Clear();
    }

    internal static void Prefix(EnvMan __instance, ref float dt)
    {
        float game = dt;
        dt = Step.Take(Time.realtimeSinceStartupAsDouble, game);
        if (__instance.IsTimeSkipping())
        {
            CreatureFixes.Night.Counter.Count(dt > game);
        }

        if (RuleLog.Due("NightSkipPatch", RuleLog.StatusSeconds))
        {
            RuleLog.Every("NightSkipPatch", RuleLog.StatusSeconds, $"NightSkipPatch: game={game:0.000}s -> " +
                                                                   $"{dt:0.000}s");
        }
    }
}
