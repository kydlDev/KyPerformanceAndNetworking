// RecordMemory.cs - The last version of every record that went over one connection (NET-09).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     The last version of every record that went over one connection (NET-09). The sending side and the receiving side
///     each have one. Messages arrive complete and in order, and both sides forget by the same rule after the same
///     message, so both always hold the same. A checksum over the whole message proves it every time.
/// </summary>
internal sealed class RecordMemory
{
    /// <summary>After so many messages without it a record is forgotten: about half a minute.</summary>
    internal const int KeptMessages = 600;

    /// <summary>With more bytes than this everything is forgotten.</summary>
    internal const int MostBytes = 1 << 22;

    /// <summary>Longer records, for example changed ground, are not remembered.</summary>
    internal const int LongestRecord = 1 << 14;

    private const int IdBytes = 12;

    // versions, owner and place stand before the length of the fields
    private const int BeforeFields = 26;
    private const int NumberBytes = 4;
    private const int CleanEvery = 64;

    private readonly Dictionary<(long User, uint Id), Entry> _known = new();
    private readonly List<((long User, uint Id) Id, int Start, int Length)> _parts = new();
    private int _bytes;
    private byte[] _message;
    private int _messages;

    /// <summary>The records that are remembered.</summary>
    internal IReadOnlyCollection<(long User, uint Id)> Known => _known.Keys;

    /// <summary>
    ///     Makes a message smaller. Expected outcome: null when it does not look like the game's; it counts only after
    ///     <see cref="Commit" />.
    /// </summary>
    internal byte[] Shrink(byte[] message)
    {
        _parts.Clear();
        _message = message;
        using var target = new MemoryStream(message.Length);
        using var to = new BinaryWriter(target);
        int place = Head(message);
        bool right = place > 0;
        bool more = right;
        if (right)
        {
            to.Write(message, 0, place);
        }

        while (more)
        {
            (right, more, place) = ShrinkOne(message, place, to);
        }

        byte[] small = right ? target.ToArray() : null;
        if (RuleLog.Due("RecordMemory.Shrink", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Shrink", RuleLog.DetailSeconds, $"RecordMemory.Shrink: {_parts.Count} " +
                                                                        $"record(s), {message.Length} -> " +
                                                                        $"{small?.Length} bytes");
        }

        return small;
    }

    /// <summary>
    ///     Gives back the whole message. Expected outcome: null when it is not exactly what the other side had; it
    ///     counts only after <see cref="Commit" />.
    /// </summary>
    internal byte[] Expand(byte[] small, int size, uint check)
    {
        _parts.Clear();
        _message = null;
        if (size is > 0 and <= Packing.Most)
        {
            try
            {
                _message = TryWhole(small, size, out byte[] whole) ? whole : null;
            }
            catch (Exception ex) when (ex is EndOfStreamException or NotSupportedException)
            {
                // shorter than it says, or longer than the whole message was
                RuleLog.Verbose($"RecordMemory.Expand: {ex.GetType().FullName}: {ex.Message}");
            }
        }

        _message = _message != null && _message.Length == size && Packing.Check(_message) == check ? _message : null;
        if (RuleLog.Due("RecordMemory.Expand", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Expand", RuleLog.DetailSeconds, $"RecordMemory.Expand: {small.Length} -> " +
                                                                        $"{_message?.Length} of {size} bytes");
        }

        return _message;
    }

    /// <summary>The message is on its way, or has arrived: its records are the last versions now.</summary>
    internal void Commit()
    {
        _messages++;
        foreach (((long User, uint Id) id, int start, int length) in _parts)
        {
            Remember(id, start, length);
        }

        if (_messages % CleanEvery == 0)
        {
            foreach ((long User, uint Id) old in _known.Where(one => one.Value.Message < _messages - KeptMessages)
                         .Select(one => one.Key).ToList())
            {
                Forget(old);
            }
        }

        if (_bytes > MostBytes)
        {
            _known.Clear();
            _bytes = 0;
        }

        if (RuleLog.Due("RecordMemory.Commit", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Commit", RuleLog.DetailSeconds, $"RecordMemory.Commit: message {_messages}, " +
                                                                        $"{_known.Count} record(s), {_bytes} bytes");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"RecordMemory.Clear: {_known.Count} record(s)");
        _known.Clear();
        _parts.Clear();
        _message = null;
        _bytes = 0;
        _messages = 0;
    }

    // the ids of objects that left the area stand first; returns where the records start, 0 when it cannot be
    private static int Head(byte[] message)
    {
        int count = message.Length >= NumberBytes ? BitConverter.ToInt32(message, 0) : -1;
        long end = NumberBytes + (long)count * IdBytes;
        int place = count >= 0 && end + IdBytes <= message.Length ? (int)end : 0;
        if (RuleLog.Due("RecordMemory.Head", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Head", RuleLog.DetailSeconds, $"RecordMemory.Head: {count} id(s), returns " +
                                                                      $"{place}");
        }

        return place;
    }

    private (bool Right, bool More, int Place) ShrinkOne(byte[] message, int place, BinaryWriter to)
    {
        bool right = place + IdBytes <= message.Length;
        bool more = false;
        int next = place;
        if (right)
        {
            (long User, uint Id) id = (BitConverter.ToInt64(message, place), BitConverter.ToUInt32(message, place + 8));
            more = id.User != 0L || id.Id != 0u;

            // after the last record everything else goes along as it is
            to.Write(message, place, more ? IdBytes : message.Length - place);
            int start = place + IdBytes;
            int length = more ? LengthAt(message, start) : 0;
            right = length >= 0;
            more = more && right;
            if (more)
            {
                byte[] old = _known.TryGetValue(id, out Entry entry) ? entry.Data : null;
                ChangedBytes.Write(old, message, start, length, to);
                _parts.Add((id, start, length));
                next = start + length;
            }
        }

        if (RuleLog.Due("RecordMemory.ShrinkOne", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.ShrinkOne", RuleLog.DetailSeconds, $"RecordMemory.ShrinkOne: at {place}, " +
                                                                           $"right={right}, more={more}");
        }

        return (right, more, next);
    }

    // the length of a record without its id, -1 when it does not fit into the message
    private static int LengthAt(byte[] message, int start)
    {
        int end = start + BeforeFields + NumberBytes;
        int fields = end <= message.Length ? BitConverter.ToInt32(message, end - NumberBytes) : -1;
        int length = fields >= 0 && end + (long)fields <= message.Length ? BeforeFields + NumberBytes + fields : -1;
        if (RuleLog.Due("RecordMemory.LengthAt", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.LengthAt", RuleLog.DetailSeconds, $"RecordMemory.LengthAt: returns {length}");
        }

        return length;
    }

    private bool TryWhole(byte[] small, int size, out byte[] whole)
    {
        using var from = new BinaryReader(new MemoryStream(small));
        whole = new byte[size];
        using var target = new MemoryStream(whole);
        using var to = new BinaryWriter(target);
        int head = Head(small);
        to.Write(from.ReadBytes(head));
        bool more = head > 0;
        bool right = more;
        while (more)
        {
            (long User, uint Id) id = (from.ReadInt64(), from.ReadUInt32());
            more = id.User != 0L || id.Id != 0u;
            to.Write(id.User);
            to.Write(id.Id);
            if (more)
            {
                byte[] old = _known.TryGetValue(id, out Entry entry) ? entry.Data : null;
                byte[] record = ChangedBytes.Read(old, from, size);
                right = record != null;
                more = right;
                if (right)
                {
                    _parts.Add((id, (int)target.Position, record.Length));
                    to.Write(record);
                }
            }
        }

        to.Write(from.ReadBytes(small.Length - (int)from.BaseStream.Position));
        right = right && target.Position == size;
        if (RuleLog.Due("RecordMemory.Whole", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Whole", RuleLog.DetailSeconds, $"RecordMemory.Whole: {_parts.Count} " +
                                                                       $"record(s), right={right}");
        }

        return right;
    }

    private void Remember((long User, uint Id) id, int start, int length)
    {
        if (length > LongestRecord)
        {
            Forget(id);
        }
        else
        {
            if (!_known.TryGetValue(id, out Entry entry) || entry.Data.Length != length)
            {
                Forget(id);
                entry = new Entry(new byte[length]);
                _known[id] = entry;
                _bytes += length;
            }

            Buffer.BlockCopy(_message, start, entry.Data, 0, length);
            entry.Message = _messages;
        }

        if (RuleLog.Due("RecordMemory.Remember", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Remember", RuleLog.DetailSeconds, $"RecordMemory.Remember: {length} bytes");
        }
    }

    private void Forget((long User, uint Id) id)
    {
        bool known = _known.TryGetValue(id, out Entry entry);
        if (known)
        {
            _bytes -= entry.Data.Length;
            _known.Remove(id);
        }

        if (RuleLog.Due("RecordMemory.Forget", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RecordMemory.Forget", RuleLog.DetailSeconds, $"RecordMemory.Forget: known={known}");
        }
    }

    private sealed class Entry
    {
        internal Entry(byte[] data)
        {
            Data = data;
            if (RuleLog.Due("RecordMemory.Entry", RuleLog.DetailSeconds))
            {
                RuleLog.Every("RecordMemory.Entry", RuleLog.DetailSeconds, $"RecordMemory.Entry: {data.Length} bytes");
            }
        }

        internal byte[] Data { get; }

        internal int Message { get; set; }
    }
}
