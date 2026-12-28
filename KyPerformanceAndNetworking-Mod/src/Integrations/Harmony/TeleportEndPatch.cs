// TeleportEndPatch.cs - The loading screen of a portal ends when the place is ready (STR-17).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The loading screen of a portal ends when the place is ready (STR-17). Only the game's clock is set forward to
///     the end of its fixed wait; its own checks of the floor and the objects follow as always.
/// </summary>
[HarmonyPatch(typeof(Player), "UpdateTeleport")]
internal static class TeleportEndPatch
{
    // the fixed wait in the game's method
    private const float GameWait = 8f;

    internal static void Prefix(bool ___m_teleporting, bool ___m_distantTeleport, Vector3 ___m_teleportTargetPos,
        ref float ___m_teleportTimer, out bool __state)
    {
        __state = ___m_teleporting && ___m_distantTeleport;
        try
        {
            if (___m_teleporting && ___m_distantTeleport)
            {
                ___m_teleportTimer = BlackRules.Clock(___m_teleportTimer, BlackPicture.IsBlack);
            }

            if (___m_teleporting && ___m_distantTeleport && ___m_teleportTimer <= GameWait &&
                Arrival.IsReady(___m_teleportTargetPos, ___m_teleportTimer))
            {
                ModLog.Verbose($"TeleportEndPatch: ready after {___m_teleportTimer:0.0}s");
                ___m_teleportTimer = GameWait + BlackRules.JustAfter;
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"TeleportEndPatch: the game waits as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(LoadingFeature.Arriving, ex);
        }

        if (RuleLog.Due("TeleportEndPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TeleportEndPatch", RuleLog.DetailSeconds, $"TeleportEndPatch: " +
                                                                     $"teleporting={___m_teleporting}");
        }
    }

    internal static void Postfix(bool ___m_teleporting, bool __state)
    {
        if (__state && !___m_teleporting)
        {
            Arrival.Ended();
        }

        if (RuleLog.Due("TeleportEndPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TeleportEndPatch.Postfix", RuleLog.DetailSeconds, $"TeleportEndPatch.Postfix: was on his " +
                                                                             $"way={__state}");
        }
    }
}
