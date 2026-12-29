// PortalColourPatch.cs - A portal whose colour is settled does not set it in every frame (SIM-39).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A portal whose colour is settled does not set it in every frame (SIM-39).</summary>
[HarmonyPatch(typeof(TeleportWorld), "Update")]
internal static class PortalColourPatch
{
    internal static bool Prefix(TeleportWorld __instance, bool ___m_hadTarget, float ___m_colorAlpha)
    {
        bool run = PortalColours.Must(__instance, ___m_hadTarget, ___m_colorAlpha);
        if (RuleLog.Due("PortalColourPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PortalColourPatch", RuleLog.DetailSeconds, $"PortalColourPatch: runs={run}");
        }

        return run;
    }
}
