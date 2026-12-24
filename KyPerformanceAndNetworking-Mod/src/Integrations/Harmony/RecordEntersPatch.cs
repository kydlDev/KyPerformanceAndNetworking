// RecordEntersPatch.cs - A record is in a zone since now (FND-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A record is in a zone since now (FND-01).</summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.AddToSector))]
internal static class RecordEntersPatch
{
    internal static void Postfix(ZDO zdo, ZoneSystem.SectorIndex sectorIndex)
    {
        try
        {
            Changes.Entered(zdo, sectorIndex.Sector);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RecordEntersPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(Changes.Unit, ex);
        }

        if (RuleLog.Due("RecordEntersPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordEntersPatch", RuleLog.DetailSeconds, $"RecordEntersPatch: zones " +
                                                                      $"watched={Changes.Zones.Watched}");
        }
    }
}
