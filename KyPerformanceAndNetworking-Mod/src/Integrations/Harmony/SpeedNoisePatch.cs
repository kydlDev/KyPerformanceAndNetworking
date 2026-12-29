// SpeedNoisePatch.cs - The speed of a creature is only stored when the others can see a difference (NET-07).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The speed of a creature is only stored when the others can see a difference (NET-07).</summary>
// kydl:read-only-observer - it only leaves out a value for the others; the creature itself does not change.
[HarmonyPatch(typeof(Character), "SyncVelocity")]
internal static class SpeedNoisePatch
{
    internal static bool Prefix(Character __instance, ZNetView ___m_nview, Rigidbody ___m_body,
        ref Vector3 ___m_bodyVelocityCached)
    {
        bool ours = !__instance.IsPlayer();
        if (ours)
        {
            Vector3 speed = ___m_body.linearVelocity;
            bool tells = QuietRules.TellsSpeed(speed.magnitude, (speed - ___m_bodyVelocityCached).magnitude,
                ___m_bodyVelocityCached.magnitude) && !QuietMovers.WaitsUnseen(__instance.gameObject);
            if (tells)
            {
                Vector3 stored = speed.magnitude < QuietRules.StillSpeed ? Vector3.zero : speed;
                ___m_nview.GetZDO().Set(ZDOVars.s_bodyVelocity, stored);
                ___m_bodyVelocityCached = stored;
            }

            RecordUnits.Movers.Counter.Count(tells);
        }

        if (RuleLog.Due("SpeedNoisePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpeedNoisePatch", RuleLog.DetailSeconds, $"SpeedNoisePatch: {__instance.name}, ours={ours}");
        }

        return !ours;
    }
}
