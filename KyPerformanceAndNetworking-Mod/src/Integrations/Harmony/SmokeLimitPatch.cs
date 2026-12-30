// SmokeLimitPatch.cs - Too many fires make no more smoke than physics can carry, and none goes out for it (SIM-28).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Too many fires make no more smoke than physics can carry, and none goes out for it (SIM-28). A fire whose
///     chimney is blocked still notices that. While there is no room, new puffs in the open fade from the start, so the
///     smoke stays low as in the game.
/// </summary>
[HarmonyPatch(typeof(SmokeSpawner), nameof(SmokeSpawner.CustomUpdate))]
internal static class SmokeLimitPatch
{
    private static readonly Func<SmokeSpawner, bool> TestBlocked =
        AccessTools.MethodDelegate<Func<SmokeSpawner, bool>>(AccessTools.Method(typeof(SmokeSpawner), "TestBlocked"));

    private static float _refusedAt = float.MinValue;

    /// <summary>New puffs fade from the start when there is no room, unless a test wants the old way.</summary>
    internal static bool FadesAtOnce { get; set; } = true;

    internal static void Forget()
    {
        ModLog.Verbose($"SmokeLimitPatch.Forget: last refused at {_refusedAt:0}s");
        _refusedAt = float.MinValue;
        OpenFires.Forget();
    }

    internal static bool Prefix(SmokeSpawner __instance, float deltaTime, float time, ref float ___m_time,
        ref float ___m_lastSpawnTime, out int __state)
    {
        bool run = true;
        __state = Smoke.Instances.Count;
        try
        {
            run = ___m_time + deltaTime <= __instance.m_interval || SmokeLimit.MayMakeOne(Smoke.Instances.Count);
            if (!run)
            {
                ___m_time = 0f;
                _refusedAt = time;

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

    internal static void Postfix(SmokeSpawner __instance, float time, int __state)
    {
        bool fades = false;
        try
        {
            int count = Smoke.Instances.Count;
            fades = count > __state && FadesAtOnce && SmokeLimit.IsCrowded(time, _refusedAt) &&
                    OpenFires.IsHarmless(__instance, time);
            if (fades && Smoke.Instances[count - 1] is Smoke puff)
            {
                puff.StartFadeOut();

                // as in the game each new puff pushes the oldest one out, or the first hundred rise as bright balls
                Smoke.FadeOldest();

                // nothing is above it, so it may rise while it fades
                puff.GetComponent<Rigidbody>().isKinematic = false;
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SmokeLimitPatch.Postfix: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(AmbienceFeature.SmokeBodies, ex);
        }

        if (RuleLog.Due("SmokeLimitPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SmokeLimitPatch.Postfix", RuleLog.DetailSeconds, $"SmokeLimitPatch.Postfix: {__state} " +
                                                                            $"puff(s) before, fades={fades}");
        }
    }
}
