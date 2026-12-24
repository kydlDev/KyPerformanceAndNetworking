// SpawnWaitPatch.cs - The loading screen of a login ends when the place is ready, and waits for the bed (STR-17, 19).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The loading screen of a login ends when the place is ready, and waits for the bed (STR-17, STR-19).
/// </summary>
[HarmonyPatch(typeof(Game), "FindSpawnPoint")]
internal static class SpawnWaitPatch
{
    internal static bool Prefix(Game __instance, PlayerProfile ___m_playerProfile, bool ___m_respawnAfterDeath,
        ref float ___m_respawnWait, ref bool __result, out Vector3 point, out bool usedLogoutPoint)
    {
        bool run = true;
        point = Vector3.zero;
        usedLogoutPoint = false;
        try
        {
            bool logout = !___m_respawnAfterDeath && ___m_playerProfile.HaveLogoutPoint();
            bool late = ___m_respawnWait > __instance.m_respawnLoadDuration;
            if ((logout || ___m_playerProfile.HaveCustomSpawnPoint()) && !late &&
                Arrival.IsReady(ZNet.instance.GetReferencePosition(), ___m_respawnWait))
            {
                ___m_respawnWait = __instance.m_respawnLoadDuration;
            }

            run = logout || !late || !Arrival.WaitsForBed(___m_playerProfile);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SpawnWaitPatch: the game waits as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Arriving, ex);
        }

        __result = false;
        if (RuleLog.Due("SpawnWaitPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnWaitPatch", RuleLog.DetailSeconds, $"SpawnWaitPatch: waited {___m_respawnWait:0.0}s, " +
                                                                   $"returns {run}");
        }

        return run;
    }
}
