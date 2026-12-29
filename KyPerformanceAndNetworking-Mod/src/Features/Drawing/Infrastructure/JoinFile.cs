// JoinFile.cs - The joined models of a block of buildings as bytes for the store on the disk (REN-15).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     The joined models of a block of buildings as bytes for the store on the disk (REN-15). The name comes from every
///     point and every place that is joined, so a block that looks different in anything has another name.
/// </summary>
internal static class JoinFile
{
    private const int Word = 4;
    private const int Corner = 2;

    // two corners of the box around it, three numbers each
    private const int BoxNumbers = 6;

    internal static string NameOf(IEnumerable<JoinGroup> groups)
    {
        var key = new ContentKey();
        foreach (JoinGroup group in groups)
        {
            key.Add((uint)group.Parts.Count);
            foreach ((PointSource source, Matrix4x4 at, Vector2 shift) in group.Parts)
            {
                key.Add(source.Key);
                for (int i = 0; i < 16; i++)
                {
                    key.Add(Bits(at[i]));
                }

                key.Add(Bits(shift.x));
                key.Add(Bits(shift.y));
            }
        }

        return key.ToString();
    }

    /// <summary>The name of all numbers of a model.</summary>
    internal static ContentKey KeyOf(PointSource source)
    {
        var key = new ContentKey();
        Add(ref key, source.Places, one => new[] { one.x, one.y, one.z });
        Add(ref key, source.Normals, one => new[] { one.x, one.y, one.z });
        Add(ref key, source.Sides, one => new[] { one.x, one.y, one.z, one.w });
        Add(ref key, source.Colors, one => new float[] { one.r, one.g, one.b, one.a });
        Add(ref key, source.Looks, one => new[] { one.x, one.y });
        Add(ref key, source.Others, one => new[] { one.x, one.y });
        Add(ref key, source.Corners, one => new float[] { one });
        return key;
    }

    internal static byte[] Save(IReadOnlyList<JoinGroup> groups, uint[] words, int wordCount, uint[] large,
        int largeCount, ushort[] small, int smallCount)
    {
        float[] boxes = new float[groups.Count * BoxNumbers];
        for (int i = 0; i < groups.Count; i++)
        {
            Vector3 low = groups[i].Bounds.min;
            Vector3 high = groups[i].Bounds.max;
            new[] { low.x, low.y, low.z, high.x, high.y, high.z }.CopyTo(boxes, i * BoxNumbers);
        }

        int[] sizes = { groups.Count, wordCount, largeCount, smallCount };
        byte[] all = new byte[Size(sizes)];
        int at = 0;
        at = Put(sizes, sizes.Length * Word, all, at);
        at = Put(boxes, boxes.Length * Word, all, at);
        at = Put(words, wordCount * Word, all, at);
        at = Put(large, largeCount * Word, all, at);
        Put(small, smallCount * Corner, all, at);
        return all;
    }

    /// <summary>Expected outcome: false when the sizes are not those of this block; nothing is changed then.</summary>
    internal static bool TryLoad(byte[] all, IReadOnlyList<JoinGroup> groups, uint[] words, int wordCount, uint[] large,
        int largeCount, ushort[] small, int smallCount)
    {
        int[] sizes = { groups.Count, wordCount, largeCount, smallCount };
        int[] stored = new int[sizes.Length];
        bool fits = all != null && all.Length == Size(sizes);
        if (fits)
        {
            Buffer.BlockCopy(all, 0, stored, 0, sizes.Length * Word);
            fits = stored[0] == sizes[0] && stored[1] == sizes[1] && stored[2] == sizes[2] && stored[3] == sizes[3];
        }

        if (fits)
        {
            float[] boxes = new float[groups.Count * BoxNumbers];
            int at = sizes.Length * Word;
            at = Get(all, at, boxes, boxes.Length * Word);
            at = Get(all, at, words, wordCount * Word);
            at = Get(all, at, large, largeCount * Word);
            Get(all, at, small, smallCount * Corner);
            for (int i = 0; i < groups.Count; i++)
            {
                int b = i * BoxNumbers;
                var box = new Bounds();
                box.SetMinMax(new Vector3(boxes[b], boxes[b + 1], boxes[b + 2]),
                    new Vector3(boxes[b + 3], boxes[b + 4], boxes[b + 5]));
                groups[i].Bounds = box;
            }
        }

        return fits;
    }

    private static int Size(IReadOnlyList<int> sizes)
    {
        return (sizes.Count + sizes[0] * BoxNumbers + sizes[1] + sizes[2]) * Word + sizes[3] * Corner;
    }

    private static void Add<TOne>(ref ContentKey key, TOne[] all, Func<TOne, float[]> numbers)
    {
        key.Add((uint)all.Length);
        foreach (TOne one in all)
        {
            foreach (float number in numbers(one))
            {
                key.Add(Bits(number));
            }
        }
    }

    private static uint Bits(float number)
    {
        return BitConverter.ToUInt32(BitConverter.GetBytes(number), 0);
    }

    private static int Put(Array from, int bytes, byte[] all, int at)
    {
        Buffer.BlockCopy(from, 0, all, at, bytes);
        return at + bytes;
    }

    private static int Get(byte[] all, int at, Array to, int bytes)
    {
        Buffer.BlockCopy(all, at, to, 0, bytes);
        return at + bytes;
    }
}
