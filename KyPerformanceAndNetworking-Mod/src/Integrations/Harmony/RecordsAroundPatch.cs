// RecordsAroundPatch.cs - Only the records a player does not have yet, instead of all around him (NET-06).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Only the records a player does not have yet, instead of all around him (NET-06). Everybody else who asks for the
///     records around a place gets the game's own answer.
/// </summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.FindSectorObjects))]
internal static class RecordsAroundPatch
{
    internal static bool Prefix(ZDOMan __instance, Vector2s sector, SimulationDistance simulationDistance,
        List<ZDO> sectorObjects, List<ZDO> distantSectorObjects, out bool __state)
    {
        bool run = true;
        __state = false;
        try
        {
            __state = SendList.Prepare(__instance, sector, simulationDistance);
            run = !__state || CheckMode.GameRunsToo(NetworkingFeature.List);
            if (!run)
            {
                SendList.HandOver(sectorObjects, distantSectorObjects);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"RecordsAroundPatch: the game's own way goes on - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(NetworkingFeature.List, ex);
            sectorObjects.Clear();
            distantSectorObjects?.Clear();
            __state = false;
            run = true;
        }

        if (RuleLog.Due("RecordsAroundPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordsAroundPatch", RuleLog.DetailSeconds, $"RecordsAroundPatch: the game's method " +
                                                                       $"runs={run}");
        }

        return run;
    }

    internal static void Postfix(List<ZDO> sectorObjects, List<ZDO> distantSectorObjects, bool __state,
        bool __runOriginal)
    {
        if (__state && CheckMode.CanCompare(NetworkingFeature.List, __runOriginal))
        {
            SendList.Compare(sectorObjects, distantSectorObjects);
        }

        if (RuleLog.Due("RecordsAroundPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordsAroundPatch.Postfix", RuleLog.DetailSeconds,
                $"RecordsAroundPatch.Postfix: send list={__state}, the game ran={__runOriginal}");
        }
    }
}
