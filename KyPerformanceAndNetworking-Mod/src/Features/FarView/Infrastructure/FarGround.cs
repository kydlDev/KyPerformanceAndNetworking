// FarGround.cs - Ground that was dug or raised is seen from afar (REN-19).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.FarView.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.FarView.Infrastructure;

/// <summary>
///     Ground that was dug or raised is seen from afar (REN-19). The game builds the far land from the formulas of the
///     world alone, so a hill that somebody made appears out of nothing. Here the far tiles take the changes from the
///     records that this PC has.
/// </summary>
internal static class FarGround
{
    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly Dictionary<ZDOID, (uint Revision, float[] Changes)> Read = new();

    /// <summary>A far tile is being built; its heights are in this list.</summary>
    internal static void Add(Heightmap tile, List<float> heights)
    {
        int side = tile.m_width + 1;
        float half = tile.m_width * tile.m_scale / 2f;
        Vector3 corner = tile.transform.position - new Vector3(half, 0f, half);
        int changed = 0;
        for (int i = 0; i < heights.Count; i++)
        {
            Vector3 at = corner + new Vector3(i % side * tile.m_scale, 0f, i / side * tile.m_scale);
            float change = ChangeAt(at, tile.m_scale);
            heights[i] += change;
            changed += Mathf.Approximately(change, 0f) ? 0 : 1;
        }

        FarGroundFeature.Ground.Counter.Count(changed > 0);
        RuleLog.Verbose($"FarGround.Add: {changed} of {heights.Count} point(s) of a tile of {tile.m_scale} m");
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"FarGround.Forget: {Read.Count} zone(s)");
        Read.Clear();
    }

    private static float ChangeAt(Vector3 at, float scale)
    {
        Vector2s zone = ZoneSystem.GetZone(at);
        List<ZDO> records = Sectors(ZDOMan.instance)[ZoneSystem.SectorToIndex(zone).Sector];
        ZDO record = records?.FirstOrDefault(one => one.GetByteArray(ZDOVars.s_TCData) != null);
        float[] changes = record == null ? null : ChangesOf(record);
        Vector3 inside = at - ZoneSystem.GetZonePos(zone);
        return RuleLog.Decision("FarGround.ChangeAt",
            changes == null ? 0f : ChangeRules.Around(changes, inside.x, inside.z, scale));
    }

    private static float[] ChangesOf(ZDO record)
    {
        if (!Read.TryGetValue(record.m_uid, out (uint Revision, float[] Changes) one) ||
            one.Revision != record.DataRevision)
        {
            one = (record.DataRevision, Unpack(record));
            Read[record.m_uid] = one;
        }

        return RuleLog.Decision("FarGround.ChangesOf", one.Changes);
    }

    // the form in which the game stores it: a head, then for every point whether it was changed and by how much
    private static float[] Unpack(ZDO record)
    {
        var package = new ZPackage(Utils.Decompress(record.GetByteArray(ZDOVars.s_TCData)));
        package.ReadInt();
        package.ReadInt();
        package.ReadVector3();
        package.ReadSingle();
        float[] changes = new float[package.ReadInt()];
        for (int i = 0; i < changes.Length; i++)
        {
            changes[i] = package.ReadBool() ? package.ReadSingle() + package.ReadSingle() : 0f;
        }

        return RuleLog.Decision("FarGround.Unpack", changes);
    }
}
