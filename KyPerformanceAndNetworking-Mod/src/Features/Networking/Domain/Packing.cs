// Packing.cs - Makes data smaller for the way, and takes nothing broken or poisoned on the other side (NET-10).

using System;
using System.IO;
using System.IO.Compression;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Makes data smaller for the way, and takes nothing broken or poisoned on the other side (NET-10): the size is
///     known before, there is a limit for it and for how much a byte may grow, and a checksum at the end.
/// </summary>
internal static class Packing
{
    private const double WorthIt = 0.9d;

    /// <summary>Smaller data is not worth it.</summary>
    internal const int Least = 600;

    /// <summary>The largest data that is packed, in bytes.</summary>
    internal const int Most = 1 << 19;

    /// <summary>The largest pack: with the rest of its message it stays below the limit of our messages.</summary>
    internal const int MostPacked = 60000;

    // the format itself cannot do more than about a thousand; real records reach ten
    private const int MostGrowth = 100;
    private const uint AdlerBase = 65521;
    private const int Block = 4096;

    /// <summary>Expected outcome: null when it does not get at least a tenth smaller.</summary>
    internal static byte[] Pack(byte[] data)
    {
        byte[] packed = null;
        if (data.Length is >= Least and <= Most)
        {
            using var target = new MemoryStream(data.Length);
            using (var stream = new DeflateStream(target, CompressionLevel.Fastest, true))
            {
                stream.Write(data, 0, data.Length);
            }

            packed = target.Length < data.Length * WorthIt && target.Length <= MostPacked ? target.ToArray() : null;
        }

        if (RuleLog.Due("Packing.Pack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Packing.Pack", RuleLog.DetailSeconds, $"Packing.Pack: {data.Length} -> {packed?.Length} " +
                                                                 $"bytes");
        }

        return packed;
    }

    /// <summary>Expected outcome: false for anything that is not exactly what the other side packed.</summary>
    internal static bool TryUnpack(byte[] packed, int size, uint check, out byte[] data)
    {
        data = null;
        bool right = false;
        bool possible = size is >= Least and <= Most && packed.Length <= MostPacked &&
                        size <= (long)packed.Length * MostGrowth;
        try
        {
            right = possible && TryRead(packed, size, out data) && Check(data) == check;
        }
        catch (InvalidDataException ex)
        {
            RuleLog.Verbose($"Packing.TryUnpack: {ex.GetType().FullName}: {ex.Message}");
        }

        data = right ? data : null;
        if (RuleLog.Due("Packing.TryUnpack", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Packing.TryUnpack", RuleLog.DetailSeconds, $"Packing.TryUnpack: {packed.Length} -> {size} " +
                                                                      $"bytes, possible={possible}, right={right}");
        }

        return right;
    }

    /// <summary>A sum over all bytes and their order (Adler-32).</summary>
    internal static uint Check(byte[] data)
    {
        uint low = 1;
        uint high = 0;
        foreach (byte one in data)
        {
            low = (low + one) % AdlerBase;
            high = (high + low) % AdlerBase;
        }

        uint sum = (high << 16) | low;
        if (RuleLog.Due("Packing.Check", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Packing.Check", RuleLog.DetailSeconds, $"Packing.Check: {data.Length} bytes, returns {sum}");
        }

        return sum;
    }

    // never reads more than was said, so a small message cannot fill the memory
    private static bool TryRead(byte[] packed, int size, out byte[] data)
    {
        data = new byte[size];
        using var stream = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress);
        int all = 0;
        int read = stream.Read(data, 0, Math.Min(Block, size));
        while (read > 0)
        {
            all += read;
            read = all < size ? stream.Read(data, all, Math.Min(Block, size - all)) : 0;
        }

        bool whole = all == size && stream.ReadByte() < 0;
        if (RuleLog.Due("Packing.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Packing.Read", RuleLog.DetailSeconds, $"Packing.TryRead: {all} of {size} bytes, " +
                                                                 $"whole={whole}");
        }

        return whole;
    }
}
