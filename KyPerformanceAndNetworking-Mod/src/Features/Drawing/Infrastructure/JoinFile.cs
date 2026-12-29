// JoinFile.cs - The joined models of a block of buildings as bytes for the store on the disk (REN-15).

using System;
using System.Collections.Generic;
using System.Linq;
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
    private const int PlaceNumbers = 3;
    private const int MatrixNumbers = 16;

    internal static string NameOf(IEnumerable<JoinGroup> groups)
    {
        var key = new ContentKey();
        foreach (JoinGroup group in groups)
        {
            key.Add((uint)group.Parts.Count);
            foreach ((PointSource source, Matrix4x4 at, Vector2 shift) in group.Parts)
            {
                key.Add(source.Key);
                for (int i = 0; i < MatrixNumbers; i++)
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

    internal static byte[] Save(IReadOnlyList<JoinGroup> groups, JoinNumbers numbers)
    {
        float[] boxes = new float[groups.Count * BoxNumbers];
        for (int i = 0; i < groups.Count; i++)
        {
            Vector3 low = groups[i].Bounds.min;
            Vector3 high = groups[i].Bounds.max;
            new[] { low.x, low.y, low.z, high.x, high.y, high.z }.CopyTo(boxes, i * BoxNumbers);
        }

        int[] sizes = SizesOf(groups, numbers);
        byte[] all = new byte[Size(groups, numbers)];
        int at = 0;
        at = Put(sizes, sizes.Length * Word, all, at);
        at = Put(boxes, boxes.Length * Word, all, at);
        at = Put(numbers.Words, numbers.WordCount * Word, all, at);
        at = Put(numbers.Large, numbers.LargeCount * Word, all, at);
        Put(numbers.Small, numbers.SmallCount * Corner, all, at);
        return all;
    }

    /// <summary>Expected outcome: false when the sizes are not those of this block; nothing is changed then.</summary>
    internal static bool TryLoad(byte[] all, IReadOnlyList<JoinGroup> groups, JoinNumbers numbers)
    {
        int[] sizes = SizesOf(groups, numbers);
        int[] stored = new int[sizes.Length];
        bool fits = all != null && all.Length == Size(groups, numbers);
        if (fits)
        {
            Buffer.BlockCopy(all, 0, stored, 0, sizes.Length * Word);
            fits = !sizes.Where((size, i) => stored[i] != size).Any();
        }

        if (fits)
        {
            float[] boxes = new float[groups.Count * BoxNumbers];
            int at = sizes.Length * Word;
            at = Get(all, at, boxes, boxes.Length * Word);
            at = Get(all, at, numbers.Words, numbers.WordCount * Word);
            at = Get(all, at, numbers.Large, numbers.LargeCount * Word);
            Get(all, at, numbers.Small, numbers.SmallCount * Corner);
            for (int i = 0; i < groups.Count; i++)
            {
                var box = new Bounds();
                box.SetMinMax(PlaceAt(boxes, i * BoxNumbers), PlaceAt(boxes, i * BoxNumbers + PlaceNumbers));
                groups[i].Bounds = box;
            }
        }

        return fits;
    }

    private static Vector3 PlaceAt(float[] all, int at)
    {
        const int up = 1, north = 2;
        return new Vector3(all[at], all[at + up], all[at + north]);
    }

    private static int[] SizesOf(IReadOnlyCollection<JoinGroup> groups, JoinNumbers numbers)
    {
        return new[] { groups.Count, numbers.WordCount, numbers.LargeCount, numbers.SmallCount };
    }

    private static int Size(IReadOnlyCollection<JoinGroup> groups, JoinNumbers numbers)
    {
        int words = SizesOf(groups, numbers).Length + groups.Count * BoxNumbers + numbers.WordCount +
                    numbers.LargeCount;
        return words * Word + numbers.SmallCount * Corner;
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
