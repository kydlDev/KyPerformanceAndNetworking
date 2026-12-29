// StoredBytes.cs - The form of a stored file: a head that tells whether the rest is whole (FND-12).

using System;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>The form of a stored file: a head that tells whether the rest is whole (FND-12).</summary>
internal static class StoredBytes
{
    /// <summary>Another number when what is stored changes; older files are thrown away then.</summary>
    internal const uint Form = 1;

    /// <summary>Bytes before the content.</summary>
    internal const int Head = 16;

    private const uint Mark = 0x4E41504B;
    private const int Word = 4;
    private const int LengthAt = 2 * Word;
    private const int SumAt = 3 * Word;
    private const uint Prime = 16777619;
    private const uint Start = 2166136261;

    /// <summary>The bytes of the head for this content.</summary>
    internal static byte[] HeadOf(byte[] content)
    {
        byte[] head = new byte[Head];
        Put(head, 0, Mark);
        Put(head, Word, Form);
        Put(head, LengthAt, (uint)content.Length);
        Put(head, SumAt, Sum(content, 0));
        return head;
    }

    /// <summary>Expected outcome: the content, or null for a file of another form or a damaged one.</summary>
    internal static byte[] Open(byte[] file)
    {
        bool ours = file.Length >= Head && Get(file, 0) == Mark && Get(file, Word) == Form;
        bool whole = ours && Get(file, LengthAt) == (uint)(file.Length - Head) && Get(file, SumAt) == Sum(file, Head);
        byte[] content = null;
        if (whole)
        {
            content = new byte[file.Length - Head];
            Buffer.BlockCopy(file, Head, content, 0, content.Length);
        }

        return content;
    }

    // four bytes at once: a block has megabytes
    private static uint Sum(byte[] all, int from)
    {
        uint sum = Start;
        int i = from;
        for (; i + Word <= all.Length; i += Word)
        {
            sum = (sum ^ BitConverter.ToUInt32(all, i)) * Prime;
        }

        for (; i < all.Length; i++)
        {
            sum = (sum ^ all[i]) * Prime;
        }

        return sum;
    }

    private static void Put(byte[] all, int at, uint number)
    {
        BitConverter.GetBytes(number).CopyTo(all, at);
    }

    private static uint Get(byte[] all, int at)
    {
        return BitConverter.ToUInt32(all, at);
    }
}
