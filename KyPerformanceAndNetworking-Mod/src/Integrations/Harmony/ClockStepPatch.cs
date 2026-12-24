// ClockStepPatch.cs - Every step of the world clock takes a small part of the correction with it (NET-21).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Every step of the world clock takes a small part of the correction with it (NET-21).</summary>
[HarmonyPatch(typeof(ZNet), "UpdateNetTime")]
internal static class ClockStepPatch
{
    internal static void Postfix(float dt, ref double ___m_netTime)
    {
        ___m_netTime += WorldClock.Step(dt);
        if (RuleLog.Due("ClockStepPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClockStepPatch", RuleLog.DetailSeconds, $"ClockStepPatch: {___m_netTime:0.00}s");
        }
    }
}
