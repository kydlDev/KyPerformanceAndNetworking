// RecordReceivedPatch.cs - New values of a record came from another PC (FND-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>New values of a record came from another PC (FND-01).</summary>
[HarmonyPatch(typeof(ZDO), "Deserialize")]
internal static class RecordReceivedPatch
{
    internal static void Postfix(ZDO __instance)
    {
        try
        {
            Changes.CameIn(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RecordReceivedPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(Changes.Unit, ex);
        }

        if (RuleLog.Due("RecordReceivedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordReceivedPatch", RuleLog.DetailSeconds, $"RecordReceivedPatch: zones " +
                                                                        $"watched={Changes.Zones.Watched}");
        }
    }
}
