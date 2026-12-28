// RulesForAnyInputTests.cs - property-based tests: rules that hold for every input (NET-05, NET-09, NET-10, FND-02).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FsCheck;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Tests.Common;
using Random = System.Random;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>
///     Rules that hold for every input. What comes over the line is written by somebody else, so nothing about it is
///     sure; and a record that comes out with one wrong byte can cost a player his chest.
/// </summary>
public class RulesForAnyInputTests
{
    private static Gen<byte[]> Bytes(int most)
    {
        return from length in Gen.Choose(0, most)
               from data in Gen.ArrayOf(length, Gen.Choose(0, 255).Select(one => (byte)one))
               select data;
    }

    // a new version of a record: some bytes other ones, some taken out, some put in
    private static Gen<(byte[] Old, byte[] New)> Versions()
    {
        return from old in Bytes(400)
               from seed in Gen.Choose(0, int.MaxValue - 1)
               from changes in Gen.Choose(0, 6)
               select (old, Changed(old, changes, new Random(seed)));
    }

    private static byte[] Changed(byte[] old, int changes, Random random)
    {
        var data = old.ToList();
        for (int i = 0; i < changes; i++)
        {
            int place = random.Next(data.Count + 1);
            int length = random.Next(1, 12);
            int kind = random.Next(3);
            if (kind != 0)
            {
                data.RemoveRange(place, Math.Min(length, data.Count - place));
            }

            if (kind != 1)
            {
                data.InsertRange(place, Enumerable.Range(0, length).Select(_ => (byte)random.Next(256)));
            }
        }

        return data.ToArray();
    }

    [Test]
    public void ChangedBytes_GiveBackTheNewVersion_AndNeverCostMuch()
    {
        Props.Check(Prop.ForAll(Versions().ToArbitrary(), version =>
        {
            using var stream = new MemoryStream();
            var to = new BinaryWriter(stream);
            byte[] around = new byte[] { 9, 9 }.Concat(version.New).Concat(new byte[] { 9 }).ToArray();
            ChangedBytes.Write(version.Old, around, 2, version.New.Length, to);
            long size = stream.Length;
            stream.Position = 0;
            byte[] back = ChangedBytes.Read(version.Old, new BinaryReader(stream), 100000);
            return back != null && back.SequenceEqual(version.New) && stream.Position == size &&
                   size <= version.New.Length + 4;
        }), 2000);
    }

    [Test]
    public void ChangedBytes_AnyBytesOfAStranger_AreRefusedOrStayInTheLimit()
    {
        Props.Check(Prop.ForAll(Bytes(60).ToArbitrary(), Bytes(60).ToArbitrary(), (old, bytes) =>
        {
            byte[] back = null;
            try
            {
                back = ChangedBytes.Read(old, new BinaryReader(new MemoryStream(bytes)), 500);
            }
            catch (EndOfStreamException)
            {
                // the caller expects this one
            }

            return back == null || back.Length <= 500;
        }), 5000);
    }

    [Test]
    public void ChangedBytes_AnyNumber_ComesBack()
    {
        Props.Check(Prop.ForAll(Arb.Generate<int>().Select(Math.Abs).Where(one => one >= 0).ToArbitrary(), number =>
        {
            using var stream = new MemoryStream();
            ChangedBytes.WriteNumber(new BinaryWriter(stream), number);
            stream.Position = 0;
            return ChangedBytes.ReadNumber(new BinaryReader(stream)) == number;
        }));
        using var largest = new MemoryStream();
        ChangedBytes.WriteNumber(new BinaryWriter(largest), int.MaxValue);
        largest.Position = 0;
        Assert.That(ChangedBytes.ReadNumber(new BinaryReader(largest)), Is.EqualTo(int.MaxValue));
    }

    [Test]
    public void Packing_IsRightOrRefused()
    {
        Gen<byte[]> repeating = from part in Bytes(50)
                                from times in Gen.Choose(0, 200)
                                select Enumerable.Repeat(part, times).SelectMany(one => one).ToArray();
        Props.Check(Prop.ForAll(repeating.ToArbitrary(), data =>
        {
            byte[] packed = Packing.Pack(data);
            bool right = packed == null || (Packing.TryUnpack(packed, data.Length, Packing.Check(data),
                out byte[] back) && back.SequenceEqual(data));
            // the other side makes room for a hundredfold at most
            return right || data.Length > packed.Length * 100L;
        }));
        Props.Check(Prop.ForAll(Bytes(200).ToArbitrary(), Gen.Choose(0, 5000).ToArbitrary(), (packed, size) =>
            !Packing.TryUnpack(packed, size, 0u, out byte[] back) && back == null));
    }

    [Test]
    public void NearestFew_KeepsTheBest_AlsoBesideAThingWithoutAPlace()
    {
        var value = Gen.Frequency(Tuple.Create(9, Props.GameFloat(50f)),
            Tuple.Create(1, Gen.Elements(float.NaN, float.PositiveInfinity)));
        var list = Gen.ListOf(value).Select(all => all.ToArray()).ToArbitrary();
        Props.Check(Prop.ForAll(list, Gen.Choose(1, 20).ToArbitrary(), (values, most) =>
        {
            var few = new NearestFew<int>(most);
            int gone = values.Select((one, i) => few.Add(i, one, out int _)).Count(one => one);
            var kept = new Queue<int>();
            few.MoveTo(kept);
            int[] best = values.Select((one, i) => (Place: i, Value: float.IsNaN(one) ? float.PositiveInfinity : one))
                .OrderBy(one => one.Value).ThenBy(one => one.Place).Take(most).Select(one => one.Place).ToArray();
            return kept.SequenceEqual(best) && gone + kept.Count == values.Length;
        }), 2000);
    }

    [Test]
    public void FrameBudget_StaysInItsLimits_WhateverTheFramesDo()
    {
        Gen<(int Ms, bool Loads)> frame = from ms in Gen.Frequency(Tuple.Create(8, Gen.Choose(4, 40)),
                                              Tuple.Create(1, Gen.Choose(41, 5000)))
                                          from loads in Gen.Choose(0, 9)
                                          select (ms, loads == 0);
        Props.Check(Prop.ForAll(Gen.ListOf(frame).ToArbitrary(), frames =>
        {
            var budget = new FrameBudget();
            bool right = true;
            foreach ((int ms, bool loads) in frames)
            {
                budget.Open(ms, loads);
                right &= loads
                    ? budget.TotalMs.CompareTo(FrameBudget.LoadingMs) == 0
                    : budget.TotalMs is >= FrameBudget.LeastMs and <= FrameBudget.MostMs;
                foreach (WorkPriority priority in Enum.GetValues(typeof(WorkPriority)))
                {
                    double granted = budget.Grant(priority, 3d, false);
                    right &= granted is >= 0d and <= 3d && budget.Grant(priority, 3d, true).CompareTo(3d) == 0;
                    budget.Spend(granted);
                }
            }

            return right;
        }));
    }
}
