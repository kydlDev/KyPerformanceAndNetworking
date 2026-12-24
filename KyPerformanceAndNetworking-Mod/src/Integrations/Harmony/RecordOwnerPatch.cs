// RecordOwnerPatch.cs - The owner of a record is written (FND-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The owner of a record is written (FND-01).</summary>
[HarmonyPatch(typeof(ZDO), "SetOwnerInternal")]
internal static class RecordOwnerPatch
{
    internal static void Prefix(ZDO __instance, long uid)
    {
        try
        {
            Changes.OwnerIsSet(__instance, uid);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RecordOwnerPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(Changes.Unit, ex);
        }

        if (RuleLog.Due("RecordOwnerPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordOwnerPatch", RuleLog.DetailSeconds, $"RecordOwnerPatch: zones " +
                                                                     $"watched={Changes.Zones.Watched}");
        }
    }
}
