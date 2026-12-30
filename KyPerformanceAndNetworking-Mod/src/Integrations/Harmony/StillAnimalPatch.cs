// StillAnimalPatch.cs - The step of one creature's body (SIM-06b).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The step of one creature's body (SIM-06b).</summary>
// kydl:read-only-observer - it leaves out steps of a body that does not move and adds the time to the next one.
[HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
internal static class StillAnimalPatch
{
    internal static bool Prefix(Character __instance, ref float dt, Vector3 ___m_moveDir, Vector3 ___m_pushForce,
        Rigidbody ___m_body, SEMan ___m_seman)
    {
        bool run = true;
        try
        {
            if (!__instance.IsPlayer() && ___m_body != null)
            {
                bool moves = ___m_moveDir != Vector3.zero || ___m_body.linearVelocity.sqrMagnitude >
                    RestRules.StillSpeed * RestRules.StillSpeed;
                run = StillAnimals.Runs(__instance, moves, ___m_pushForce, ___m_seman, ref dt);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"StillAnimalPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(RestFeature.Still, ex);
        }

        if (RuleLog.Due("StillAnimalPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StillAnimalPatch", RuleLog.DetailSeconds, $"StillAnimalPatch: the game's method runs={run}");
        }

        return run;
    }
}
