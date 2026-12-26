// PortalPartnerPatch.cs - A portal looks for its partner only among portals with the same name (NET-31).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A portal looks for its partner only among portals with the same name (NET-31).</summary>
[HarmonyPatch(typeof(Game), "FindRandomUnconnectedPortal")]
internal static class PortalPartnerPatch
{
    internal static bool Prefix(Game __instance, List<ZDO> portals, ZDO skip, string tag, ref ZDO __result)
    {
        bool run = false;
        try
        {
            __result = OpenPortals.Partner(__instance, portals, skip, tag);
            NetworkingFeature.OpenOnes.Counter.Count(true);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PortalPartnerPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.OpenOnes, ex);
            run = true;
        }

        return RuleLog.Decision("PortalPartnerPatch", run);
    }
}
