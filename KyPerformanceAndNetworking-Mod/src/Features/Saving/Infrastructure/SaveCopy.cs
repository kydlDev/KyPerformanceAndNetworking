// SaveCopy.cs - Copies the values of the objects a save writes, and only of those (SAV-01, CHK-03).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     Copies the values of the objects a save writes, and only of those (SAV-01). The game goes through every object
///     of the world, although it writes only the areas that changed. Its copy also shares its memory with the live
///     object, so a value that is added while the save is being written can push another one out of it (CHK-03). Here
///     each copy stands on its own.
/// </summary>
internal static class SaveCopy
{
    private const string ObjectsField = "m_objectsByChunk";
    private const string ObjectsOfChunk = "Item2";
    private static readonly FieldInfo SaveData = AccessTools.Field(typeof(ZDOMan), "m_saveData");

    private static readonly Action RegenerateConnections =
        AccessTools.MethodDelegate<Action>(AccessTools.Method(typeof(ZDOExtraData), "RegenerateConnectionHashData"));

    private static readonly Stopwatch Clock = new();

    /// <summary>
    ///     Expected outcome: true when everything the save reads was copied; false leaves it to the game.
    /// </summary>
    internal static bool TryRun()
    {
        Clock.Restart();
        HashSet<ZDOID> ids = FindIds();
        bool found = ids != null && SaveShare.IsWorthIt(ids.Count, ZDOMan.instance.NrOfObjects());
        if (found)
        {
            RegenerateConnections();
            int values = Copy<float>(ids, "s_floats", "s_saveFloats") +
                         Copy<Vector3>(ids, "s_vec3", "s_saveVec3s") +
                         Copy<Quaternion>(ids, "s_quats", "s_saveQuats") +
                         Copy<int>(ids, "s_ints", "s_saveInts") +
                         Copy<long>(ids, "s_longs", "s_saveLongs") +
                         Copy<string>(ids, "s_strings", "s_saveStrings") +
                         Copy<byte[]>(ids, "s_byteArrays", "s_saveByteArrays");
            CopyConnections();
            SaveCopyFeature.Copying.Counter.Count(true);
            ModLog.Info($"World save: copied {values} value(s) of {ids.Count} object(s) in " +
                        $"{Clock.Elapsed.TotalMilliseconds:0.0} ms");
        }

        ModLog.Verbose($"SaveCopy.TryRun: {ids?.Count ?? -1} object(s) of the save, copied here={found}");
        return found;
    }

    // the lists of objects the game has just made for this save
    private static HashSet<ZDOID> FindIds()
    {
        object data = SaveData.GetValue(ZDOMan.instance);
        FieldInfo field = data == null ? null : AccessTools.Field(data.GetType(), ObjectsField);
        var chunks = field?.GetValue(data) as IEnumerable;
        HashSet<ZDOID> ids = chunks == null ? null : new HashSet<ZDOID>();
        if (ids != null)
        {
            foreach (object chunk in chunks)
            {
                var records = (List<ZDO>)AccessTools.Property(chunk.GetType(), ObjectsOfChunk).GetValue(chunk);
                foreach (ZDO record in records)
                {
                    ids.Add(record.m_uid);
                }
            }
        }

        ModLog.Verbose($"SaveCopy.FindIds: {ids?.Count ?? 0} object(s), save data known={data != null}");
        return ids;
    }

    private static int Copy<T>(HashSet<ZDOID> ids, string from, string to)
    {
        Dictionary<ZDOID, BinarySearchDictionary<int, T>> live = Table<T>(from);
        var copies = new Dictionary<ZDOID, BinarySearchDictionary<int, T>>(ids.Count);
        int count = 0;
        foreach (ZDOID id in ids)
        {
            if (live.TryGetValue(id, out BinarySearchDictionary<int, T> values) && values.Count > 0)
            {
                copies.Add(id, CopyOf(values));
                count += values.Count;
            }
        }

        Table<T>(to) = copies;
        ModLog.Verbose($"SaveCopy.Copy: {from}, {count} value(s) of {copies.Count} object(s), all={live.Count}");
        return count;
    }

    // one of the game's tables of values, by the name of its field
    private static ref Dictionary<ZDOID, BinarySearchDictionary<int, T>> Table<T>(string field)
    {
        ModLog.Verbose($"SaveCopy.Table: {field}, values of type {typeof(T).Name}");
        return ref AccessTools.StaticFieldRefAccess<Dictionary<ZDOID, BinarySearchDictionary<int, T>>>(
            typeof(ZDOExtraData), field);
    }

    private static BinarySearchDictionary<int, T> CopyOf<T>(BinarySearchDictionary<int, T> values)
    {
        var copy = new BinarySearchDictionary<int, T>();
        copy.Reserve(values.Count);
        foreach (KeyValuePair<int, T> value in values)
        {
            copy.Add(value.Key, value.Value);
        }

        if (RuleLog.Due("SaveCopy.CopyOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SaveCopy.CopyOf", RuleLog.DetailSeconds, $"SaveCopy.CopyOf: {copy.Count} value(s)");
        }

        return copy;
    }

    private static void CopyConnections()
    {
        ref Dictionary<ZDOID, ZDOConnectionHashData> live =
            ref AccessTools.StaticFieldRefAccess<Dictionary<ZDOID, ZDOConnectionHashData>>(typeof(ZDOExtraData),
                "s_connectionsHashData");
        AccessTools.StaticFieldRefAccess<Dictionary<ZDOID, ZDOConnectionHashData>>(typeof(ZDOExtraData),
            "s_saveConnections") = new Dictionary<ZDOID, ZDOConnectionHashData>(live);
        ModLog.Verbose($"SaveCopy.CopyConnections: {live.Count} connection(s)");
    }
}
