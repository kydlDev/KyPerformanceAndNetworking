// HeldEdits.cs - What the server changed on objects of other players, until their owners know it (NET-23).

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     What the server changed on objects of other players, until their owners know it (NET-23). A message that the
///     owner sent before he knew brings the old value back; then the new one is put in again. As soon as he must know,
///     nothing is held any more, so his own later changes are never undone.
/// </summary>
internal sealed class HeldEdits<TRecord>
{
    /// <summary>After this the owner is right.</summary>
    internal const double Seconds = 30d;

    /// <summary>More objects than this are not held.</summary>
    internal const int Most = 4096;

    /// <summary>
    ///     So many old values of one field are remembered, the newest ones. A value that changes all the time would
    ///     fill the memory otherwise, and each change is compared with all of them.
    /// </summary>
    internal const int OldValues = 32;

    private const int LargestStep = 10;

    private readonly Dictionary<TRecord, Held> _held = new();

    internal int Count => _held.Count;

    /// <summary>All records with held changes; a copy, so they can be dropped while it is gone through.</summary>
    internal IReadOnlyList<TRecord> All()
    {
        return RuleLog.Decision("HeldEdits.All", _held.Keys.ToList());
    }

    internal bool Holds(TRecord record)
    {
        return RuleLog.Decision("HeldEdits.Holds", _held.ContainsKey(record));
    }

    /// <summary>The server changed a value. Expected outcome: false when there are too many already.</summary>
    internal bool Note(TRecord record, (byte Kind, int Hash) field, object before, object value, double now)
    {
        bool known = _held.TryGetValue(record, out Held held);
        bool taken = known || _held.Count < Most;
        if (taken)
        {
            if (held == null)
            {
                held = new Held();
                _held[record] = held;
            }

            held.Until = now + Seconds;
            held.Ticket = null;
            held.SentTwice = false;
            Edit edit = held.Fields.TryGetValue(field, out Edit earlier) ? earlier : new Edit();
            edit.Before.Add(before);
            edit.Before.RemoveAll(old => Same(old, value));
            if (edit.Before.Count > OldValues)
            {
                edit.Before.RemoveAt(0);
            }

            edit.Value = value;
            held.Fields[field] = edit;
        }

        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"HeldEdits.Note: field {field.Kind}/{field.Hash}, {_held.Count} record(s), returns " +
                            $"{taken}");
        }

        return taken;
    }

    /// <summary>
    ///     The owner's version came in. Expected outcome: the fields where he still has an old value, with the value
    ///     they must get. A third value is his own change, so that field is not held any more.
    /// </summary>
    internal IReadOnlyList<((byte Kind, int Hash) Field, object Value)> Judge(TRecord record,
        Func<(byte Kind, int Hash), object> read)
    {
        Held held = _held[record];
        var back = new List<((byte Kind, int Hash) Field, object Value)>();
        foreach (KeyValuePair<(byte Kind, int Hash), Edit> one in held.Fields.ToList())
        {
            object theirs = read(one.Key);
            if (one.Value.Before.Exists(old => Same(old, theirs)))
            {
                back.Add((one.Key, one.Value.Value));
            }
            else if (!Same(theirs, one.Value.Value))
            {
                held.Fields.Remove(one.Key);
            }
            else
            {
                // it arrived: the note stays until it is safe
            }
        }

        if (back.Count > 0)
        {
            held.Tries++;
            held.Ticket = null;
        }

        // his message shows the server's values, so he knows them
        if (back.Count == 0)
        {
            _held.Remove(record);
        }

        RuleLog.Verbose($"HeldEdits.Judge: {back.Count} put back, {held.Fields.Count} held, try {held.Tries}");
        return back;
    }

    /// <summary>
    ///     How far above both versions the next one must be. The owner of a moving object is several versions ahead
    ///     when ours arrives, so every further try jumps twice as far.
    /// </summary>
    internal uint Step(TRecord record)
    {
        return RuleLog.Decision("HeldEdits.Step", 1u << Math.Min(_held[record].Tries, LargestStep));
    }

    /// <summary>Everything that is held of a record.</summary>
    internal IReadOnlyList<((byte Kind, int Hash) Field, object Value)> Of(TRecord record)
    {
        if (RuleLog.Due("HeldEdits.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldEdits.Of", RuleLog.DetailSeconds, $"HeldEdits.Of: {_held[record].Fields.Count} " +
                                                                 $"field(s) held");
        }

        return _held[record].Fields.Select(one => (one.Key, one.Value.Value)).ToList();
    }

    /// <summary>The number of the echo that proves that the owner knows it; null while it is not sent.</summary>
    internal long? Ticket(TRecord record)
    {
        return RuleLog.Decision("HeldEdits.Ticket", _held[record].Ticket);
    }

    internal void Sent(TRecord record, long ticket)
    {
        _held[record].Ticket = ticket;
        RuleLog.Verbose($"HeldEdits.Sent: waits for echo {ticket}");
    }

    /// <summary>
    ///     The owner has read our version. When he had just made one of his own with the same number, he kept his and
    ///     believes that we have it, so he says nothing. Expected outcome: true the first time; then the record is sent
    ///     once more with a higher number.
    /// </summary>
    internal bool OnceMore(TRecord record)
    {
        Held held = _held[record];
        bool more = !held.SentTwice;
        held.SentTwice = true;
        held.Ticket = null;
        RuleLog.Verbose($"HeldEdits.OnceMore: returns {more}");
        return more;
    }

    /// <summary>The owner knows it, or there is no owner any more.</summary>
    internal void Release(TRecord record)
    {
        bool held = _held.Remove(record);
        RuleLog.Verbose($"HeldEdits.Release: was held={held}, {_held.Count} left");
    }

    /// <summary>Expected outcome: how many were given up because their time was over.</summary>
    internal int Expire(double now)
    {
        var old = _held.Where(one => one.Value.Until < now).Select(one => one.Key).ToList();
        old.ForEach(Release);
        if (RuleLog.Due("HeldEdits.Expire", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HeldEdits.Expire", RuleLog.DetailSeconds, $"HeldEdits.Expire: returns {old.Count}");
        }

        return old.Count;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"HeldEdits.Clear: {_held.Count} held");
        _held.Clear();
    }

    // bytes are equal when their content is; everything else knows it by itself
    private static bool Same(object one, object other)
    {
        return RuleLog.Decision("HeldEdits.Same", StructuralComparisons.StructuralEqualityComparer.Equals(one, other));
    }

    private sealed class Held
    {
        internal Dictionary<(byte Kind, int Hash), Edit> Fields { get; } = new();
        internal double Until { get; set; }
        internal int Tries { get; set; }
        internal bool SentTwice { get; set; }
        internal long? Ticket { get; set; }
    }

    private sealed class Edit
    {
        internal List<object> Before { get; } = new();
        internal object Value { get; set; }
    }
}
