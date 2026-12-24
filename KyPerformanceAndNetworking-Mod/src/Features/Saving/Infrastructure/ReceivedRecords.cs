// ReceivedRecords.cs - A record that came from another player marks its area for the next save (SAV-03).

using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     A record that came from another player marks its area for the next save (SAV-03). The game writes only marked
///     areas, and marks one when the server itself changes something there. A chest that a player filled was written
///     only if something else in its area changed too. The game reads only newer records here, so each one is a real
///     change.
/// </summary>
internal static class ReceivedRecords
{
    internal static void Mark(ZDO record)
    {
        bool saved = ZNet.instance.IsServer() && record.Persistent;

        // portals are kept in a file of their own
        bool portal = saved && Game.instance.PortalPrefabHash.Contains(record.GetPrefab());
        if (portal)
        {
            ZDOMan.instance.SetDirtyPortals();
        }
        else if (saved)
        {
            ZDOMan.instance.SetDirtySector(record);
        }
        else
        {
            // not part of the saved world
        }

        SavingFeature.Received.Counter.Count(saved);
        if (RuleLog.Due("ReceivedRecords.Mark", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReceivedRecords.Mark", RuleLog.DetailSeconds,
                $"ReceivedRecords.Mark: prefab={record.GetPrefab()}, saved={saved}, portal={portal}");
        }
    }
}
