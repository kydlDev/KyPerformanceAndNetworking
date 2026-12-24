// SpawnCount.cs - Counts all kinds of creatures around a zone in one go (SIM-08).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Counts all kinds of creatures around a zone in one go (SIM-08). The game goes through the whole list of objects
///     once for every kind that may appear, about thirty times a second and zone. A list tells by its own number
///     whether it changed since the last count, so the answer is always the game's.
/// </summary>
internal static class SpawnCount
{
    private static readonly AccessTools.FieldRef<List<ZDO>, int> Version =
        AccessTools.FieldRefAccess<List<ZDO>, int>("_version");

    private static readonly Dictionary<int, (int All, int FromRaids)> Counts = new();
    private static readonly Dictionary<GameObject, int> Hashes = new();
    private static List<ZDO> _list;
    private static int _version;

    internal static int Of(GameObject prefab, List<ZDO> records, bool raidsOnly)
    {
        bool known = ReferenceEquals(records, _list) && Version(records) == _version;
        if (!known)
        {
            Count(records);
        }

        Counts.TryGetValue(HashOf(prefab), out (int All, int FromRaids) count);
        CreaturesFeature.Spawning.Counter.Count(known);
        if (RuleLog.Due("SpawnCount.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnCount.Of", RuleLog.DetailSeconds, $"SpawnCount.Of: {prefab.name} -> {count}, counted " +
                                                                  $"before={known}");
        }

        return raidsOnly ? count.FromRaids : count.All;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SpawnCount.Forget: {Hashes.Count} prefab(s)");
        Counts.Clear();
        Hashes.Clear();
        _list = null;
    }

    private static void Count(List<ZDO> records)
    {
        Counts.Clear();
        foreach (ZDO record in records)
        {
            Counts.TryGetValue(record.GetPrefab(), out (int All, int FromRaids) count);
            int raid = record.GetBool(ZDOVars.s_eventCreature) ? 1 : 0;
            Counts[record.GetPrefab()] = (count.All + 1, count.FromRaids + raid);
        }

        _list = records;
        _version = Version(records);
        if (RuleLog.Due("SpawnCount.Count", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnCount.Count", RuleLog.DetailSeconds, $"SpawnCount.Count: {records.Count} object(s), " +
                                                                     $"{Counts.Count} kind(s)");
        }
    }

    // the name of a prefab is made new at every question, so its number is kept
    private static int HashOf(GameObject prefab)
    {
        if (!Hashes.TryGetValue(prefab, out int hash))
        {
            hash = prefab.name.GetStableHashCode();
            Hashes[prefab] = hash;
        }

        if (RuleLog.Due("SpawnCount.HashOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpawnCount.HashOf", RuleLog.DetailSeconds, $"SpawnCount.HashOf: {Hashes.Count} known, " +
                                                                      $"returns {hash}");
        }

        return hash;
    }
}
