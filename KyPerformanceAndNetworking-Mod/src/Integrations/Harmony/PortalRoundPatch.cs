// PortalRoundPatch.cs - The game begins to connect open portals (NET-31).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The game begins to connect open portals (NET-31).</summary>
[HarmonyPatch(typeof(Game), nameof(Game.ConnectPortals))]
internal static class PortalRoundPatch
{
    internal static void Prefix()
    {
        OpenPortals.Begin();
        if (RuleLog.Due("PortalRoundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PortalRoundPatch", RuleLog.DetailSeconds, $"PortalRoundPatch: at {nameof(Game)}");
        }
    }
}
