// ChangedBytes.cs - Writes only the bytes that differ from the last version of a record (NET-09).

using System;
using System.IO;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Writes only the bytes that differ from the last version of a record (NET-09). It knows nothing about fields, so
///     it fits every record of the game and of other mods, and a value that is gone is gone on the other side too.
/// </summary>
internal static class ChangedBytes
{
    internal const byte Whole = 0;
    internal const byte SameLength = 1;
    internal const byte OtherLength = 2;

    // a gap of equal bytes that is shorter than its own description is sent along
    private const int LeastGap = 3;
    private const int SevenBits = 7;
    private const int More = 0x80;
    private const int LongestNumber = 28;

    /// <summary>Writes a new version. Expected outcome: true when the old one was used.</summary>
    /// <param name="old">The last version, or null.</param>
    /// <param name="data">Holds the new version.</param>
    /// <param name="start">Where the new version starts.</param>
    /// <param name="length">How long the new version is.</param>
    /// <param name="to">Takes the result.</param>
    internal static bool Write(byte[] old, byte[] data, int start, int length, BinaryWriter to)
    {
        long place = to.BaseStream.Position;
        bool used = old != null;
        if (used && old.Length == length)
        {
            to.Write(SameLength);
            WriteRuns(old, data, start, to);
        }
        else if (used)
        {
            to.Write(OtherLength);
            WriteMiddle(old, data, start, length, to);
        }
        else
        {
            // nothing to compare with
        }

        if (!used || to.BaseStream.Position - place > length)
        {
            used = false;
            to.BaseStream.Position = place;
            to.BaseStream.SetLength(place);
            to.Write(Whole);
            WriteNumber(to, length);
            to.Write(data, start, length);
        }

        if (RuleLog.Due("ChangedBytes.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.Write", RuleLog.DetailSeconds, $"ChangedBytes.Write: {length} -> " +
                                                                       $"{to.BaseStream.Position - place} bytes, " +
                                                                       $"returns {used}");
        }

        return used;
    }

    /// <summary>Reads a new version. Expected outcome: null when it cannot be right.</summary>
    internal static byte[] Read(byte[] old, BinaryReader from, int most)
    {
        byte kind = from.ReadByte();
        byte[] data = null;
        bool right = kind switch
        {
            Whole => TryReadWhole(from, most, out data),
            SameLength when old != null => TryReadRuns(old, from, out data),
            OtherLength when old != null => TryReadMiddle(old, from, most, out data),
            _ => false
        };
        data = right ? data : null;
        if (RuleLog.Due("ChangedBytes.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.Read", RuleLog.DetailSeconds, $"ChangedBytes.Read: kind {kind}, returns " +
                                                                      $"{data?.Length} bytes");
        }

        return data;
    }

    internal static void WriteNumber(BinaryWriter to, int number)
    {
        uint rest = (uint)number;
        while (rest >= More)
        {
            to.Write((byte)(rest | More));
            rest >>= SevenBits;
        }

        to.Write((byte)rest);
        if (RuleLog.Due("ChangedBytes.WriteNumber", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.WriteNumber", RuleLog.DetailSeconds, $"ChangedBytes.WriteNumber: {number}");
        }
    }

    /// <summary>Expected outcome: -1 for a number that is too long.</summary>
    internal static int ReadNumber(BinaryReader from)
    {
        uint number = 0;
        int shift = 0;
        byte part = More;
        while ((part & More) != 0 && shift <= LongestNumber)
        {
            part = from.ReadByte();
            number |= (uint)(part & (More - 1)) << shift;
            shift += SevenBits;
        }

        int result = (part & More) != 0 || number > int.MaxValue ? -1 : (int)number;
        if (RuleLog.Due("ChangedBytes.ReadNumber", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.ReadNumber", RuleLog.DetailSeconds, $"ChangedBytes.ReadNumber: returns " +
                                                                            $"{result}");
        }

        return result;
    }

    // equal bytes, changed bytes, equal bytes ... until the end
    private static void WriteRuns(byte[] old, byte[] data, int start, BinaryWriter to)
    {
        int place = 0;
        while (place < old.Length)
        {
            int first = place;
            while (first < old.Length && old[first] == data[start + first])
            {
                first++;
            }

            int end = EndOfRun(old, data, start, first);
            WriteNumber(to, first - place);
            WriteNumber(to, end - first);
            to.Write(data, start + first, end - first);
            place = end;
        }

        if (RuleLog.Due("ChangedBytes.WriteRuns", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.WriteRuns", RuleLog.DetailSeconds, $"ChangedBytes.WriteRuns: {old.Length} " +
                                                                           $"bytes compared");
        }
    }

    private static int EndOfRun(byte[] old, byte[] data, int start, int first)
    {
        int end = first;
        int equal = 0;
        for (int i = first; i < old.Length && equal < LeastGap; i++)
        {
            equal = old[i] == data[start + i] ? equal + 1 : 0;
            end = equal == 0 ? i + 1 : end;
        }

        if (RuleLog.Due("ChangedBytes.EndOfRun", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.EndOfRun", RuleLog.DetailSeconds, $"ChangedBytes.EndOfRun: {first} to {end}");
        }

        return end;
    }

    private static void WriteMiddle(byte[] old, byte[] data, int start, int length, BinaryWriter to)
    {
        int shorter = Math.Min(old.Length, length);
        int front = 0;
        while (front < shorter && old[front] == data[start + front])
        {
            front++;
        }

        int back = 0;
        while (back < shorter - front && old[old.Length - 1 - back] == data[start + length - 1 - back])
        {
            back++;
        }

        WriteNumber(to, front);
        WriteNumber(to, back);
        WriteNumber(to, length - front - back);
        to.Write(data, start + front, length - front - back);
        if (RuleLog.Due("ChangedBytes.WriteMiddle", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.WriteMiddle", RuleLog.DetailSeconds, $"ChangedBytes.WriteMiddle: {front} " +
                                                                             $"equal, {length - front - back} new, " +
                                                                             $"{back} equal");
        }
    }

    private static bool TryReadWhole(BinaryReader from, int most, out byte[] data)
    {
        int length = ReadNumber(from);
        data = length >= 0 && length <= most ? from.ReadBytes(length) : null;
        bool result = data != null && data.Length == length;
        if (RuleLog.Due("ChangedBytes.ReadWhole", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.ReadWhole", RuleLog.DetailSeconds, $"ChangedBytes.ReadWhole: {length} bytes, " +
                                                                           $"returns {result}");
        }

        return result;
    }

    private static bool TryReadRuns(byte[] old, BinaryReader from, out byte[] data)
    {
        data = (byte[])old.Clone();
        int place = 0;
        bool right = true;
        while (right && place < data.Length)
        {
            int equal = ReadNumber(from);
            int changed = ReadNumber(from);
            right = equal >= 0 && changed >= 0 && equal + (long)changed > 0 &&
                    place + (long)equal + changed <= data.Length;
            if (right)
            {
                place += equal;
                right = from.Read(data, place, changed) == changed;
                place += changed;
            }
        }

        if (RuleLog.Due("ChangedBytes.ReadRuns", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.ReadRuns", RuleLog.DetailSeconds, $"ChangedBytes.ReadRuns: {data.Length} " +
                                                                          $"bytes, right={right}");
        }

        return right;
    }

    private static bool TryReadMiddle(byte[] old, BinaryReader from, int most, out byte[] data)
    {
        int front = ReadNumber(from);
        int back = ReadNumber(from);
        int middle = ReadNumber(from);
        bool right = front >= 0 && back >= 0 && middle >= 0;
        right = right && front + (long)back <= old.Length && front + (long)back + middle <= most;
        data = null;
        if (right)
        {
            data = new byte[front + middle + back];
            Buffer.BlockCopy(old, 0, data, 0, front);
            right = from.Read(data, front, middle) == middle;
            Buffer.BlockCopy(old, old.Length - back, data, front + middle, back);
        }

        if (RuleLog.Due("ChangedBytes.ReadMiddle", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangedBytes.ReadMiddle", RuleLog.DetailSeconds, $"ChangedBytes.ReadMiddle: {front} " +
                                                                            $"equal, {middle} new, {back} equal, " +
                                                                            $"right={right}");
        }

        return right;
    }
}
