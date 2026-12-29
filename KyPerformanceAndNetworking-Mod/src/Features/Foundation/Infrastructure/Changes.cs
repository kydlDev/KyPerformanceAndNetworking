// Changes.cs - The one place that hears of every change of a record, and tells who wants to know (FND-01).

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     The one place that hears of every change of a record, and tells who wants to know (FND-01). The game has no list
///     of what changed, so without this every feature would search or patch by itself.
/// </summary>
internal static class Changes
{
    private const string Lost = "nothing tells what changed, so more is searched";

    /// <summary>What changed in the zones that somebody watches.</summary>
    internal static ZoneLogs<ZDO> Zones { get; } = new();

    internal static FeatureUnit Unit { get; } = FeatureUnits.Make("FND-01", Forget,
        new HarmonyPatchPart("FND-01", typeof(RecordEntersPatch), Lost, "ZDOMan.AddToSector"),
        new HarmonyPatchPart("FND-01", typeof(RecordChangedPatch), Lost, "ZDOMan.SetDirtySector"),
        new HarmonyPatchPart("FND-01", typeof(RecordReceivedPatch), Lost, "ZDO.Deserialize"),
        new HarmonyPatchPart("FND-01", typeof(RecordOwnerPatch), Lost, "ZDO.SetOwnerInternal"));

    /// <summary>Building pieces that go away.</summary>
    internal static FeatureUnit Pieces { get; } = FeatureUnits.Make("FND-01c", () => { },
        new HarmonyPatchPart("FND-01c", typeof(PieceGonePatch), "buildings are drawn and checked piece by piece",
            "WearNTear.OnDestroy"));

    /// <summary>A building piece fell, was taken down, or is out of reach; it is still there in this moment.</summary>
    internal static Action<WearNTear> PieceGone { get; set; }

    /// <summary>Another PC takes care of the record now; the owner of before is still in it.</summary>
    internal static Action<ZDO> OwnerChanges { get; set; }

    /// <summary>The record is new, or in another zone since now.</summary>
    internal static Action<ZDO> ZoneChanges { get; set; }

    /// <summary>New values of the record came from another PC.</summary>
    internal static Action<ZDO> Received { get; set; }

    /// <summary>The record is in this zone since now: made, moved, or come from another PC.</summary>
    internal static void Entered(ZDO record, uint zone)
    {
        Zones.Note(zone, record);
        ZoneChanges?.Invoke(record);
        if (RuleLog.Due("Changes.Entered", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Changes.Entered", RuleLog.DetailSeconds, $"Changes.Entered: zone {zone}");
        }
    }

    /// <summary>A value or the owner of the record changed on this PC.</summary>
    internal static void Changed(ZDO record)
    {
        if (Zones.Watched > 0)
        {
            Zones.Note(record.GetSectorIndex().Sector, record);
        }

        if (RuleLog.Due("Changes.Changed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Changes.Changed", RuleLog.DetailSeconds, $"Changes.Changed: zones watched={Zones.Watched}");
        }
    }

    internal static void CameIn(ZDO record)
    {
        Changed(record);
        Received?.Invoke(record);
        if (RuleLog.Due("Changes.CameIn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Changes.CameIn", RuleLog.DetailSeconds, $"Changes.CameIn: somebody " +
                                                                   $"listens={Received != null}");
        }
    }

    internal static void PieceIsGone(WearNTear piece)
    {
        PieceGone?.Invoke(piece);
        if (RuleLog.Due("Changes.PieceIsGone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Changes.PieceIsGone", RuleLog.DetailSeconds, $"Changes.PieceIsGone: somebody " +
                                                                        $"listens={PieceGone != null}");
        }
    }

    /// <summary>
    ///     The owner is written, perhaps the same one again: his number can rise all the same, so the zone hears of it
    ///     in any case.
    /// </summary>
    internal static void OwnerIsSet(ZDO record, long owner)
    {
        Changed(record);
        bool other = record.GetOwner() != owner;
        if (other)
        {
            OwnerChanges?.Invoke(record);
        }

        if (RuleLog.Due("Changes.OwnerIsSet", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Changes.OwnerIsSet", RuleLog.DetailSeconds, $"Changes.OwnerIsSet: another one={other}");
        }
    }

    private static void Forget()
    {
        ModLog.Verbose($"Changes.Forget: {Zones.Watched} zone(s) watched");
        Zones.Clear();
    }
}
