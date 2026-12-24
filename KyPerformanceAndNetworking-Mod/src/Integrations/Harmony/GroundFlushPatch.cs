// GroundFlushPatch.cs - Changed ground is stored before it is looked at again (NET-07).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Changed ground is stored before it is looked at again (NET-07).</summary>
[HarmonyPatch(typeof(TerrainComp), "Update")]
internal static class GroundFlushPatch
{
    internal static void Prefix(TerrainComp __instance)
    {
        try
        {
            GroundSaves.Flush(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"GroundFlushPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.Ground, ex);
        }

        if (RuleLog.Due("GroundFlushPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundFlushPatch", RuleLog.DetailSeconds, $"GroundFlushPatch: {__instance.name}");
        }
    }
}
