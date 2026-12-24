// GroundRecords.cs - Two records with changes of the same ground become one, nothing is lost (STR-12).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Two records with changes of the same ground become one, nothing is lost (STR-12). The game keeps one record of
///     all areas that have two at this moment, so changes of another area can be deleted with it, and it throws away
///     what only the second record had.
/// </summary>
internal static class GroundRecords
{
    private static readonly AccessTools.FieldRef<TerrainComp, ZNetView> View =
        AccessTools.FieldRefAccess<TerrainComp, ZNetView>("m_nview");

    private static readonly AccessTools.FieldRef<TerrainComp, Heightmap> Ground =
        AccessTools.FieldRefAccess<TerrainComp, Heightmap>("m_hmap");

    private static readonly AccessTools.FieldRef<TerrainComp, int> Operations =
        AccessTools.FieldRefAccess<TerrainComp, int>("m_operations");

    private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Raised =
        AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedHeight");

    private static readonly AccessTools.FieldRef<TerrainComp, float[]> Level =
        AccessTools.FieldRefAccess<TerrainComp, float[]>("m_levelDelta");

    private static readonly AccessTools.FieldRef<TerrainComp, float[]> Smooth =
        AccessTools.FieldRefAccess<TerrainComp, float[]>("m_smoothDelta");

    private static readonly AccessTools.FieldRef<TerrainComp, bool[]> Painted =
        AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedPaint");

    private static readonly AccessTools.FieldRef<TerrainComp, Color[]> Paint =
        AccessTools.FieldRefAccess<TerrainComp, Color[]>("m_paintMask");

    private static readonly Action<TerrainComp, bool> Save =
        AccessTools.MethodDelegate<Action<TerrainComp, bool>>(AccessTools.Method(typeof(TerrainComp), "Save"));

    /// <summary>Puts the records of this area together; those of other areas are not touched.</summary>
    internal static void Join(TerrainComp area, HashSet<TerrainComp> doubles, List<TerrainComp> all)
    {
        doubles.RemoveWhere(one => one == null || !View(one).IsValid());
        Vector2s zone = ZoneSystem.GetZone(area.transform.position);
        List<TerrainComp> here = doubles.Where(one => ZoneSystem.GetZone(one.transform.position) == zone)
            .OrderBy(one => View(one).GetZDO().m_uid.UserID).ThenBy(one => View(one).GetZDO().m_uid.ID).ToList();
        if (doubles.Contains(area) && here.Count > 1)
        {
            TerrainComp keeper = here[DoubleEdits.Keeper(here.Select(one => Operations(one)).ToList())];
            here.Remove(keeper);
            int taken = here.Sum(other => TakeOver(keeper, other));
            if (taken > 0)
            {
                View(keeper).ClaimOwnership();
                Save(keeper, false);
                Ground(keeper).Poke();
            }

            foreach (TerrainComp other in here)
            {
                Remove(other, all);
                doubles.Remove(other);
            }

            doubles.Remove(keeper);
            LoadingFeature.Edits.Counter.Count(true);
            ModLog.Info($"Ground at {keeper.transform.position} had {here.Count + 1} records with changes. They are " +
                        $"one now, {taken} changed points were taken over.");
        }

        else
        {
            // the other one is gone already
            doubles.Remove(area);
        }

        ModLog.Verbose($"GroundRecords.Join: {here.Count} record(s) here, {doubles.Count} left elsewhere");
    }

    private static int TakeOver(TerrainComp keeper, TerrainComp other)
    {
        int raised = DoubleEdits.TakeOver(Raised(keeper), Raised(other), point =>
        {
            Level(keeper)[point] = Level(other)[point];
            Smooth(keeper)[point] = Smooth(other)[point];
        });
        int painted = DoubleEdits.TakeOver(Painted(keeper), Painted(other),
            point => Paint(keeper)[point] = Paint(other)[point]);
        Operations(keeper) += raised + painted > 0 ? Operations(other) : 0;
        ModLog.Verbose($"GroundRecords.TakeOver: {raised} height(s), {painted} painted point(s)");
        return raised + painted;
    }

    private static void Remove(TerrainComp other, List<TerrainComp> all)
    {
        if (!View(other).HasOwner())
        {
            View(other).ClaimOwnership();
        }

        ModLog.Verbose($"GroundRecords.Remove: record with {Operations(other)} change(s), own={View(other).IsOwner()}");
        ZNetScene.instance.Destroy(other.gameObject);
        all.Remove(other);
    }
}
