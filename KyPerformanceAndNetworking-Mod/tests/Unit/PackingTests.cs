// PackingTests.cs - unit tests: a pack gives back the same bytes, and nothing broken or poisoned is taken (NET-10).

using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PackingTests
{
    [TestCase(600)]
    [TestCase(9000)]
    [TestCase(90000)]
    public void Pack_GivesBackTheSameBytes(int size)
    {
        byte[] data = Records(size, 1);
        byte[] packed = Packing.Pack(data);
        Assert.That(packed, Is.Not.Null);
        Assert.That(packed.Length, Is.LessThan(data.Length * 0.9));
        Assert.That(Packing.TryUnpack(packed, data.Length, Packing.Check(data), out byte[] back), Is.True);
        Assert.That(back, Is.EqualTo(data));
    }

    [Test]
    public void Pack_LeavesWhatDoesNotShrink()
    {
        byte[] noise = new byte[5000];
        new Random(1).NextBytes(noise);
        Assert.That(Packing.Pack(noise), Is.Null);
        Assert.That(Packing.Pack(new byte[100]), Is.Null);
        Assert.That(Packing.Pack(new byte[Packing.Most + 1]), Is.Null);
    }

    [Test]
    public void Unpack_TakesNothingDamaged_AndNeverThrows()
    {
        byte[] data = Records(8000, 2);
        byte[] packed = Packing.Pack(data);
        uint check = Packing.Check(data);
        var random = new Random(4);
        for (int round = 0; round < 3000; round++)
        {
            byte[] broken = packed.ToArray();
            broken[random.Next(broken.Length)] ^= (byte)random.Next(1, 256);
            bool taken = Packing.TryUnpack(broken, data.Length, check, out byte[] back);
            Assert.That(!taken || Enumerable.SequenceEqual(back, data), Is.True);
        }

        Assert.That(Packing.TryUnpack(packed.Take(packed.Length / 2).ToArray(), data.Length, check, out _), Is.False);
        Assert.That(Packing.TryUnpack(packed, data.Length - 1, check, out _), Is.False);
        Assert.That(Packing.TryUnpack(packed, data.Length + 1, check, out _), Is.False);
        Assert.That(Packing.TryUnpack(new byte[0], 5000, 1, out _), Is.False);
        Assert.That(Packing.TryUnpack(packed, -1, check, out _), Is.False);
        Assert.That(Packing.TryUnpack(packed, int.MaxValue, check, out _), Is.False);
    }

    [Test]
    public void Unpack_RefusesABomb()
    {
        using var target = new MemoryStream();
        using (var stream = new DeflateStream(target, CompressionLevel.Optimal, true))
        {
            stream.Write(new byte[Packing.Most], 0, Packing.Most);
        }

        byte[] bomb = target.ToArray();
        Assert.That(Packing.TryUnpack(bomb, Packing.Most, Packing.Check(new byte[Packing.Most]), out _), Is.False);
    }

    [Test]
    public void Pays_RestsAfterFiveTriesInVain()
    {
        var pays = new PackingPays();
        for (int i = 0; i < 4; i++)
        {
            pays.Tried(false, i);
        }

        pays.Tried(true, 4d);
        pays.Tried(false, 5d);
        Assert.That(pays.MayTry(6d), Is.True);
        for (int i = 0; i < 4; i++)
        {
            pays.Tried(false, 6d);
        }

        Assert.That(pays.MayTry(7d), Is.False);
        Assert.That(pays.MayTry(36d), Is.True);
    }

    [Test]
    public void Pack_TakesLittleTime()
    {
        byte[] data = Records(10000, 3);
        Packing.Pack(data);
        var clock = Stopwatch.StartNew();
        for (int i = 0; i < 100; i++)
        {
            Packing.Check(data);
            Packing.Pack(data);
        }

        TestContext.Out.WriteLine($"{clock.Elapsed.TotalMilliseconds / 100d:0.000} ms for 10 KB, " +
                                  $"{Packing.Pack(data).Length} bytes");
        Assert.That(clock.Elapsed.TotalMilliseconds / 100d, Is.LessThan(5d));
    }

    // like records of the game: an id, numbers of versions, a place, and fields named by the same few hashes
    private static byte[] Records(int size, int seed)
    {
        var random = new Random(seed);
        int[] fields = Enumerable.Range(0, 12).Select(_ => random.Next()).ToArray();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        while (stream.Length < size)
        {
            writer.Write(1234567890123L);
            writer.Write((uint)random.Next(100000));
            writer.Write((ushort)random.Next(10));
            writer.Write((uint)random.Next(500));
            writer.Write((float)(random.NextDouble() * 1000d));
            writer.Write((float)(random.NextDouble() * 50d));
            writer.Write((float)(random.NextDouble() * 1000d));
            foreach (int field in fields.Take(random.Next(3, 12)))
            {
                writer.Write(field);
                writer.Write(random.Next(3) == 0 ? random.Next() : random.Next(4));
            }
        }

        return stream.ToArray().Take(size).ToArray();
    }
}
