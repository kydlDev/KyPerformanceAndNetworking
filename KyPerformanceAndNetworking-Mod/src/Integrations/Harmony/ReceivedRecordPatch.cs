// ReceivedRecordPatch.cs - A record that came from another player marks its area for the next save (SAV-03).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A record that came from another player marks its area for the next save (SAV-03). The game writes only marked
///     areas, and marks one when the server itself changes something there. A chest that a player filled was written
///     only if something else in its area changed too. The game reads only newer records here, so each one is a real
///     change.
/// </summary>
[HarmonyPatch(typeof(ZDO), "Deserialize")]
internal static class ReceivedRecordPatch
{
    internal static void Postfix(ZDO __instance)
    {
        try
        {
            if (ZNet.instance.IsServer() && __instance.Persistent)
            {
                Mark(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ReceivedRecordPatch: the area is not marked - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(SavingFeature.Received, ex);
        }

        if (RuleLog.Due("ReceivedRecordPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReceivedRecordPatch", RuleLog.DetailSeconds,
                $"ReceivedRecordPatch: saved with the world={__instance.Persistent}");
        }
    }

    // portals are kept in a file of their own
    private static void Mark(ZDO record)
    {
        bool portal = Game.instance.PortalPrefabHash.Contains(record.GetPrefab());
        if (portal)
        {
            ZDOMan.instance.SetDirtyPortals();
        }
        else
        {
            ZDOMan.instance.SetDirtySector(record);
        }

        SavingFeature.Received.Counter.Count(true);
        if (RuleLog.Due("ReceivedRecordPatch.Mark", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReceivedRecordPatch.Mark", RuleLog.DetailSeconds,
                $"ReceivedRecordPatch.Mark: prefab={record.GetPrefab()}, portal={portal}");
        }
    }
}
