// GroundTenantsPatch.cs - A piece joins the group of its ground (SIM-05).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A piece joins the group of its ground (SIM-05).</summary>
[HarmonyPatch(typeof(WearNTear), "Start")]
internal static class GroundTenantsPatch
{
    internal static bool Prefix(WearNTear __instance)
    {
        bool joined = false;
        try
        {
            joined = GroundTenants.Join(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundTenantsPatch: the game links it - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(BuildingsFeature.Tenants, ex);
        }

        if (RuleLog.Due("GroundTenantsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundTenantsPatch", RuleLog.DetailSeconds, $"GroundTenantsPatch: {__instance.name}, " +
                                                                       $"joined={joined}");
        }

        return !joined;
    }
}
