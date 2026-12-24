// RestingThingsPatch.cs - Things of other players that stand still are left alone (SIM-06).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Things of other players that stand still are left alone (SIM-06).</summary>
[HarmonyPatch(typeof(ZSyncTransform), nameof(ZSyncTransform.CustomFixedUpdate))]
internal static class RestingThingsPatch
{
    internal static bool Prefix(ZSyncTransform __instance, ZNetView ___m_nview, Rigidbody ___m_body,
        bool ___m_isKinematicBody, out (bool Rests, Vector3 Place) __state)
    {
        __state = (false, Vector3.zero);
        try
        {
            bool rests = RestingThings.Rests(__instance, ___m_nview, ___m_body, ___m_isKinematicBody);
            __state = (rests, rests && CheckMode.On ? __instance.transform.position : Vector3.zero);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RestingThingsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Resting, ex);
        }

        bool run = !__state.Rests || CheckMode.On;
        if (RuleLog.Due("RestingThingsPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThingsPatch.Prefix", RuleLog.DetailSeconds, $"RestingThingsPatch.Prefix: returns " +
                                                                              $"{run}");
        }

        return run;
    }

    internal static void Postfix(ZSyncTransform __instance, ZNetView ___m_nview, bool ___m_isKinematicBody,
        float ___m_targetPosTimer, (bool Rests, Vector3 Place) __state)
    {
        try
        {
            if (!__state.Rests)
            {
                RestingThings.Note(__instance, ___m_nview, ___m_isKinematicBody, ___m_targetPosTimer);
            }
            else if (CheckMode.On)
            {
                RestingThings.Compare(__instance, __state.Place);
            }
            else
            {
                // left alone
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RestingThingsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MovementFeature.Resting, ex);
        }

        if (RuleLog.Due("RestingThingsPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RestingThingsPatch.Postfix", RuleLog.DetailSeconds, $"RestingThingsPatch.Postfix: " +
                                                                               $"rested={__state.Rests}");
        }
    }
}
