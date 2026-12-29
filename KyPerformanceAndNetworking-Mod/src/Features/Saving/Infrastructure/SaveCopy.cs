// SaveCopy.cs - Copies the values of the objects a save writes, and only of those (SAV-01, CHK-03).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Saving.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     Copies the values of the objects a save writes, and only of those (SAV-01). The game goes through every object
///     of the world, although it writes only the areas that changed. Its copy also shares its memory with the live
///     object, so a value that is added while the save is being written can push another one out of it (CHK-03). Here
///     each copy stands on its own. The first save ever is copied by the game, and ours is compared with it value by
///     value in the same moment; only when nothing differs do the next saves use ours, see <see cref="SaveProof" />.
/// </summary>
internal static class SaveCopy
{
    private const string ObjectsField = "m_objectsByChunk";
    private const string ObjectsOfChunk = "Item2";
    private static readonly FieldInfo SaveData = AccessTools.Field(typeof(ZDOMan), "m_saveData");

    private static readonly Action RegenerateConnections =
        AccessTools.MethodDelegate<Action>(AccessTools.Method(typeof(ZDOExtraData), "RegenerateConnectionHashData"));

    private static readonly Stopwatch Clock = new();
    private static bool _refused;

    /// <summary>Do the saves use our copy?</summary>
    internal static bool IsProven { get; private set; }

    /// <summary>Another world, or the feature is off: the next save is the first one again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"SaveCopy.Forget: proven={IsProven}, refused={_refused}");
        (IsProven, _refused) = (false, false);
    }

    /// <summary>
    ///     Expected outcome: true when everything the save reads was copied; false leaves it to the game.
    /// </summary>
    internal static bool TryRun()
    {
        Clock.Restart();
        IsProven = IsProven || (!_refused && SaveProof.IsKnown());
        var ready = new HashSet<ZDOID>();
        HashSet<ZDOID> ids = IsProven ? FindIds(ready) : null;
        bool found = ids != null && SaveShare.IsWorthIt(ids.Count, ZDOMan.instance.NrOfObjects());
        if (found)
        {
            RegenerateConnections();
            SaveTable[] tables = SaveAhead.Use(ready) ?? Tables();
            Parallel.ForEach(tables, table => table.Copy(ids, ready));
            Array.ForEach(tables, table => table.HandOver());
            int values = tables.Sum(table => table.Count);
            CopyConnections();
            SaveCopyFeature.Copying.Counter.Count(true);
            ModLog.Info($"World save: copied {values} value(s) of {ids.Count} object(s) in " +
                        $"{Clock.Elapsed.TotalMilliseconds:0.0} ms, {ready.Count} of them were ready before");
        }

        SaveAhead.Saved(ids);
        ModLog.Verbose($"SaveCopy.TryRun: {ids?.Count ?? -1} object(s) of the save, copied here={found}");
        return found;
    }

    /// <summary>The game has just made its copy: would ours be the same?</summary>
    internal static void Prove()
    {
        HashSet<ZDOID> ids = IsProven || _refused ? null : FindIds(new HashSet<ZDOID>());
        if (ids is { Count: > 0 })
        {
            Clock.Restart();
            SaveTable[] tables = Tables();
            Parallel.ForEach(tables, table => table.Compare(ids));
            int wrong = tables.Sum(table => table.Count);
            IsProven = wrong == 0;
            _refused = wrong > 0;
            SaveProof.Remember(IsProven);
            ModLog.Info($"World save: our copy of {ids.Count} object(s) compared with the game's in " +
                        $"{Clock.Elapsed.TotalMilliseconds:0.0} ms, {wrong} object(s) differ. The next saves use " +
                        $"{(IsProven ? "ours" : "the game's")}.");
        }

        ModLog.Verbose($"SaveCopy.Prove: {ids?.Count ?? -1} object(s), proven={IsProven}, refused={_refused}");
    }

    // the lists of objects the game has just made for this save
    private static HashSet<ZDOID> FindIds(HashSet<ZDOID> ready)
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
                    if (SaveAhead.IsReady(record))
                    {
                        ready.Add(record.m_uid);
                    }
                }
            }
        }

        ModLog.Verbose($"SaveCopy.FindIds: {ids?.Count ?? 0} object(s), save data known={data != null}");
        return ids;
    }

    // the seven tables of the game; reading their fields is for the main thread
    internal static SaveTable[] Tables()
    {
        SaveTable[] tables =
        {
            new SaveTable<float>("s_floats", "s_saveFloats"), new SaveTable<Vector3>("s_vec3", "s_saveVec3s"),
            new SaveTable<Quaternion>("s_quats", "s_saveQuats"), new SaveTable<int>("s_ints", "s_saveInts"),
            new SaveTable<long>("s_longs", "s_saveLongs"), new SaveTable<string>("s_strings", "s_saveStrings"),
            new SaveTable<byte[]>("s_byteArrays", "s_saveByteArrays")
        };
        ModLog.Verbose($"SaveCopy.Tables: {tables.Length}, {Environment.ProcessorCount} core(s)");
        return tables;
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
