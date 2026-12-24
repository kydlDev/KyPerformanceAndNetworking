// RecordChangedPatch.cs - A value or the owner of a record changed on this PC (FND-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A value or the owner of a record changed on this PC (FND-01).</summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.SetDirtySector))]
internal static class RecordChangedPatch
{
    internal static void Postfix(ZDO zdo)
    {
        try
        {
            Changes.Changed(zdo);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RecordChangedPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(Changes.Unit, ex);
        }

        if (RuleLog.Due("RecordChangedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordChangedPatch", RuleLog.DetailSeconds, $"RecordChangedPatch: zones " +
                                                                       $"watched={Changes.Zones.Watched}");
        }
    }
}
