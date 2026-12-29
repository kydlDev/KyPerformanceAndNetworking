// SaveTable.cs - One of the tables of values a save is written from (SAV-01, SAV-17).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     One of the tables of values a save is written from (SAV-01, SAV-17). The tables do not touch each other, so each
///     is copied by another core while the game stands still. It is made and handed over by the main thread.
/// </summary>
internal abstract class SaveTable
{
    /// <summary>Values that were copied, or objects that differ from the game's copy.</summary>
    internal int Count { get; private protected set; }

    /// <summary>Copies the values of these objects. Runs on any thread.</summary>
    /// <param name="ids">The objects the save writes.</param>
    /// <param name="ready">Those of them that were copied ahead and did not change since (SAV-02).</param>
    internal abstract void Copy(HashSet<ZDOID> ids, HashSet<ZDOID> ready);

    /// <summary>Copies the values of one object before the save (SAV-02). Main thread.</summary>
    internal abstract void Prepare(ZDOID id);

    /// <summary>Is what was copied ahead still what the object holds?</summary>
    internal abstract bool IsStill(ZDOID id);

    /// <summary>How many of these objects would be written another way than by the game? Runs on any thread.</summary>
    internal abstract void Compare(HashSet<ZDOID> ids);

    /// <summary>The save is written from our copy.</summary>
    internal abstract void HandOver();
}

/// <summary>The table of the values of one type.</summary>
internal sealed class SaveTable<T> : SaveTable
{
    private readonly Dictionary<ZDOID, BinarySearchDictionary<int, T>> _live;
    private readonly Dictionary<ZDOID, BinarySearchDictionary<int, T>> _prepared = new();
    private readonly string _to;
    private Dictionary<ZDOID, BinarySearchDictionary<int, T>> _copies;

    internal SaveTable(string from, string to)
    {
        _live = Table(from);
        _to = to;
        _copies = Table(to);
        RuleLog.Verbose($"SaveTable: {from}, {_live.Count} object(s)");
    }

    internal override void Prepare(ZDOID id)
    {
        bool has = _live.TryGetValue(id, out BinarySearchDictionary<int, T> values) && values.Count > 0;
        if (has)
        {
            _prepared[id] = CopyOf(values);
        }
        else
        {
            _prepared.Remove(id);
        }

        if (RuleLog.Due("SaveTable.Prepare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SaveTable.Prepare", RuleLog.DetailSeconds, $"SaveTable.Prepare: {_to}, has values={has}");
        }
    }

    internal override bool IsStill(ZDOID id)
    {
        bool now = _live.TryGetValue(id, out BinarySearchDictionary<int, T> values) && values.Count > 0;
        bool then = _prepared.TryGetValue(id, out BinarySearchDictionary<int, T> copied);
        return RuleLog.Decision("SaveTable.IsStill",
            now == then && (!now || values.SequenceEqual(copied, SameValue<T>.One)));
    }

    internal override void Copy(HashSet<ZDOID> ids, HashSet<ZDOID> ready)
    {
        var copies = new Dictionary<ZDOID, BinarySearchDictionary<int, T>>(ids.Count);
        foreach (ZDOID id in ids)
        {
            if (ready.Contains(id))
            {
                if (_prepared.TryGetValue(id, out BinarySearchDictionary<int, T> copied))
                {
                    copies.Add(id, copied);
                    Count += copied.Count;
                }
            }
            else if (_live.TryGetValue(id, out BinarySearchDictionary<int, T> values) && values.Count > 0)
            {
                copies.Add(id, CopyOf(values));
                Count += values.Count;
            }
            else
            {
                // nothing of this type is stored in it
            }
        }

        _copies = copies;
    }

    internal override void Compare(HashSet<ZDOID> ids)
    {
        foreach (ZDOID id in ids)
        {
            bool ours = _live.TryGetValue(id, out BinarySearchDictionary<int, T> values) && values.Count > 0;
            bool theirs = _copies.TryGetValue(id, out BinarySearchDictionary<int, T> copied) && copied.Count > 0;
            bool same = ours == theirs && (!ours || CopyOf(values).SequenceEqual(copied, SameValue<T>.One));
            Count += same ? 0 : 1;
        }
    }

    internal override void HandOver()
    {
        Table(_to) = _copies;
        RuleLog.Verbose($"SaveTable.HandOver: {_to}, {Count} value(s) of {_copies.Count} object(s)");
    }

    // one of the game's tables, by the name of its field
    private static ref Dictionary<ZDOID, BinarySearchDictionary<int, T>> Table(string field)
    {
        RuleLog.Verbose($"SaveTable.Table: {field}, values of type {typeof(T).Name}");
        return ref AccessTools.StaticFieldRefAccess<Dictionary<ZDOID, BinarySearchDictionary<int, T>>>(
            typeof(ZDOExtraData), field);
    }

    private static BinarySearchDictionary<int, T> CopyOf(BinarySearchDictionary<int, T> values)
    {
        var copy = new BinarySearchDictionary<int, T>();
        copy.Reserve(values.Count);
        foreach (KeyValuePair<int, T> value in values)
        {
            copy.Add(value.Key, value.Value);
        }

        return copy;
    }
}
