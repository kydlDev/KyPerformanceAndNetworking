// KindSearch.cs - Every object of one kind, without going through the whole world (NET-37).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Every object of one kind, without going through the whole world (NET-37). Many mods for servers ask the game for
///     all portals, wards or stones again and again, and it looks at every object of the world each time. The answer
///     has the same objects in the same order. With each search some other zones are looked at too; if one of them
///     holds what was not known, the game searches that kind by itself again.
/// </summary>
internal static class KindSearch
{
    // the game goes through so many filled zones in one call
    private const int ZonesPerCall = 400;
    private const int ChecksPerCall = 25;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly KindZones Zones = new();
    private static int _check;

    // expected outcome: the place where the next call goes on
    private static int Find(List<ZDO>[] all, int kind, List<ZDO> found, int place)
    {
        IReadOnlyList<uint> zones = Zones.From(kind, place, ZonesPerCall);
        foreach (uint zone in zones)
        {
            int before = found.Count;
            found.AddRange((all[zone] ?? new List<ZDO>()).Where(record => record.GetPrefab() == kind));
            if (found.Count == before)
            {
                Zones.Empty(kind, zone);
            }
        }

        int next = zones.Count < ZonesPerCall ? all.Length : (int)zones[zones.Count - 1] + 1;
        return RuleLog.Decision("KindSearch.Find", next);
    }

    /// <summary>
    ///     A search goes on. Expected outcome: true when it was served here up to the new place; the last step, portals
    ///     and what lies outside the world, is always the game's.
    /// </summary>
    internal static bool Serve(ZDOMan man, int kind, List<ZDO> found, ref int place, out bool follows)
    {
        List<ZDO>[] all = Sectors(man);
        bool walks = place < all.Length && ZNet.instance.IsServer();
        bool serves = walks && Zones.Knows(kind) && IsRight(all, kind);
        follows = walks && !serves && Zones.Follows(kind, found, place);
        if (serves)
        {
            place = Find(all, kind, found, place);
        }

        NetworkingFeature.Kinds.Counter.Count(serves);
        if (RuleLog.Due("KindSearch.Serve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindSearch.Serve", RuleLog.DetailSeconds, $"KindSearch.Serve: {kind}, {found.Count} " +
                                                                     $"found, next {place}, served={serves}");
        }

        return serves;
    }

    /// <summary>The game's own search has come so far: what it found tells where the kind is.</summary>
    internal static void Learn(ZDOMan man, int kind, List<ZDO> found, int before, int place)
    {
        for (int i = Math.Min(before, found.Count); i < found.Count; i++)
        {
            Zones.Note(kind, found[i].GetSectorIndex().Sector);
        }

        Zones.Learned(kind, place, place >= Sectors(man).Length);
        ModLog.Verbose($"KindSearch.Learn: {kind}, {found.Count - before} more, next {place}");
    }

    /// <summary>A record is new, in another zone, came from another PC, or knows now what it is.</summary>
    internal static void Heard(ZDO record)
    {
        if (Zones.Count > 0 && record.IsValid())
        {
            Zones.Note(record.GetPrefab(), record.GetSectorIndex().Sector);
        }

        if (RuleLog.Due("KindSearch.Heard", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindSearch.Heard", RuleLog.DetailSeconds, $"KindSearch.Heard: {Zones.Count} kind(s) asked");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"KindSearch.Forget: {Zones.Count} kind(s)");
        Zones.Clear();
        _check = 0;
    }

    // some zones it does not know of, others with every search
    private static bool IsRight(List<ZDO>[] all, int kind)
    {
        bool right = true;
        for (int i = 0; i < ChecksPerCall && right; i++)
        {
            _check = (_check + 1) % all.Length;
            List<ZDO> zone = all[_check];
            right = zone == null || Zones.Has(kind, (uint)_check) || !zone.Exists(record => record.GetPrefab() == kind);
        }

        if (!right)
        {
            Zones.Refuse(kind);
            ModLog.Warn($"NET-37: zone {_check} holds an object of kind {kind} that nobody told about. The game " +
                        $"searches this kind by itself again.");
        }

        return RuleLog.Decision("KindSearch.IsRight", right);
    }
}
