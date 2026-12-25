// SmokeLimitPatch.cs - Too many fires make no more smoke than physics can carry, and none goes out for it (SIM-28).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Too many fires make no more smoke than physics can carry, and none goes out for it (SIM-28). A fire whose
///     chimney is blocked still notices that.
/// </summary>
[HarmonyPatch(typeof(SmokeSpawner), nameof(SmokeSpawner.CustomUpdate))]
internal static class SmokeLimitPatch
{
    private static readonly Func<SmokeSpawner, bool> TestBlocked =
        AccessTools.MethodDelegate<Func<SmokeSpawner, bool>>(AccessTools.Method(typeof(SmokeSpawner), "TestBlocked"));

    internal static bool Prefix(SmokeSpawner __instance, float deltaTime, float time, ref float ___m_time,
        ref float ___m_lastSpawnTime)
    {
        bool run = true;
        try
        {
            run = ___m_time + deltaTime <= __instance.m_interval || SmokeLimit.MayMakeOne(Smoke.Instances.Count);
            if (!run)
            {
                ___m_time = 0f;

                // the game takes a fire without new smoke for blocked and puts it out
                ___m_lastSpawnTime = TestBlocked(__instance) ? ___m_lastSpawnTime : time;
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SmokeLimitPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.SmokeBodies, ex);
            run = true;
        }

        AmbienceFeature.SmokeBodies.Counter.Count(run);
        if (RuleLog.Due("SmokeLimitPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmokeLimitPatch", RuleLog.DetailSeconds, $"SmokeLimitPatch: {Smoke.Instances.Count} " +
                                                                    $"puff(s), returns {run}");
        }

        return run;
    }
}
