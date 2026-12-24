// ClockHeardPatch.cs - The server's time came in: only a large difference counts at once (NET-21).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The server's time came in: only a large difference counts at once (NET-21).</summary>
[HarmonyPatch(typeof(ZNet), "RPC_NetTime")]
internal static class ClockHeardPatch
{
    internal static void Prefix(ref double time, double ___m_netTime)
    {
        time = WorldClock.Heard(time, ___m_netTime);
        if (RuleLog.Due("ClockHeardPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ClockHeardPatch", RuleLog.DetailSeconds, $"ClockHeardPatch: {___m_netTime:0.00} -> " +
                                                                    $"{time:0.00}");
        }
    }
}
