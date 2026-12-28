// NewPathPatch.cs - Only a few creatures look for a new way in one frame (SIM-11).
// kydl:read-only-observer - reads when a creature asked for its way, it goes on with the one it has

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Domain;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Only a few creatures look for a new way in one frame (SIM-11).</summary>
[HarmonyPatch(typeof(BaseAI), "FindPath")]
internal static class NewPathPatch
{
    private static readonly AccessTools.FieldRef<BaseAI, Character> Body =
        AccessTools.FieldRefAccess<BaseAI, Character>("m_character");

    private static readonly PathTurns Turns = new();

    internal static bool Prefix(BaseAI __instance, Vector3 target, List<Vector3> ___m_path,
        Vector3 ___m_lastFindPathTarget, float ___m_lastFindPathTime, bool ___m_lastFindPathResult, ref bool __result)
    {
        bool run = true;
        try
        {
            bool hasWay = ___m_lastFindPathResult && ___m_path.Count > 0;
            run = !Turns.Waits(Time.frameCount, Body(__instance).IsBoss(), hasWay,
                Time.time - ___m_lastFindPathTime, Vector3.Distance(target, ___m_lastFindPathTarget));
            __result = run ? __result : ___m_lastFindPathResult;
        }
        catch (Exception ex)
        {
            run = true;
            ModLog.Warn($"NewPathPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Paths, ex);
        }

        if (RuleLog.Due("NewPathPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("NewPathPatch", RuleLog.DetailSeconds, $"NewPathPatch: {__instance.name}, returns {run}");
        }

        return run;
    }
}
