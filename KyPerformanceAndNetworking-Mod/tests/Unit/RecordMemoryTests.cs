// RecordMemoryTests.cs - unit tests: only changes go over the line, and the same bytes come out (NET-09).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RecordMemoryTests
{
    [Test]
    public void Changes_GiveBackTheSameBytes_InAThousandMessages()
    {
        var world = new World(1);
        RecordMemory here = new();
        RecordMemory there = new();
        long whole = 0;
        long small = 0;
        for (int i = 0; i < 1500; i++)
        {
            byte[] message = world.Message();
            byte[] changes = here.Shrink(message);
            byte[] back = there.Expand(changes, message.Length, Packing.Check(message));
            Assert.That(back, Is.EqualTo(message), $"message {i}");
            here.Commit();
            there.Commit();
            Assert.That(there.Known.Count, Is.EqualTo(here.Known.Count));
            whole += message.Length;
            small += changes.Length;
        }

        TestContext.Out.WriteLine($"{whole} -> {small} bytes");
        Assert.That(small, Is.LessThan(whole / 2));
    }

    [Test]
    public void NotSent_CountsForNothing()
    {
        var world = new World(2);
        RecordMemory here = new();
        RecordMemory there = new();
        for (int i = 0; i < 200; i++)
        {
            byte[] message = world.Message();
            byte[] changes = here.Shrink(message);
            if (i % 3 != 0)
            {
                Assert.That(there.Expand(changes, message.Length, Packing.Check(message)), Is.EqualTo(message));
                here.Commit();
                there.Commit();
            }
        }
    }

    [Test]
    public void LostMemory_IsNoticed_AndANewStartHelps()
    {
        var world = new World(3);
        RecordLine here = new();
        RecordLine there = new();
        for (int i = 0; i < 20; i++)
        {
            Assert.That(Go(here, there, world.Message()), Is.True);
        }

        there.Memory.Clear();
        byte before = here.Start;
        Assert.That(Go(here, there, world.Message()), Is.False);
        there.Break();
        Assert.That(there.Follow(before), Is.False, "what is still on its way is passed over");
        Assert.That(here.Restart(before), Is.True);
        Assert.That(here.Restart(before), Is.False, "a second request for the same start");
        for (int i = 0; i < 20; i++)
        {
            Assert.That(Go(here, there, world.Message()), Is.True);
        }
    }

    [Test]
    public void Damaged_IsNeverTaken_AndNeverThrows()
    {
        var world = new World(4);
        RecordMemory here = new();
        RecordMemory there = new();
        byte[] first = world.Message();
        here.Shrink(first);
        here.Commit();
        there.Expand(new RecordMemory().Shrink(first), first.Length, Packing.Check(first));
        there.Commit();
        byte[] message = world.Message();
        byte[] changes = here.Shrink(message);
        uint check = Packing.Check(message);
        var random = new Random(5);
        for (int i = 0; i < 5000; i++)
        {
            byte[] broken = changes.Take(i % 2 == 0 ? changes.Length : random.Next(changes.Length)).ToArray();
            if (broken.Length > 0)
            {
                broken[random.Next(broken.Length)] ^= (byte)random.Next(1, 256);
            }

            byte[] back = there.Expand(broken, message.Length, check);
            Assert.That(back == null || back.SequenceEqual(message), Is.True);
        }

        Assert.That(there.Expand(changes, -1, check), Is.Null);
        Assert.That(there.Expand(changes, int.MaxValue, check), Is.Null);
        Assert.That(there.Expand(changes, message.Length, check), Is.EqualTo(message), "and the right one still works");
    }

    [Test]
    public void AnotherForm_IsLeftToTheGame()
    {
        Assert.That(new RecordMemory().Shrink(new byte[0]), Is.Null);
        Assert.That(new RecordMemory().Shrink(new byte[] { 255, 255, 255, 255, 1, 2, 3 }), Is.Null);
        byte[] cut = new World(6).Message();
        Assert.That(new RecordMemory().Shrink(cut.Take(cut.Length - 20).ToArray()), Is.Null);
    }

    [Test]
    public void AddedBytesOfAnotherMod_GoAlong()
    {
        byte[] message = new World(7).Message().Concat(new byte[] { 1, 2, 3, 4, 5 }).ToArray();
        byte[] changes = new RecordMemory().Shrink(message);
        Assert.That(new RecordMemory().Expand(changes, message.Length, Packing.Check(message)), Is.EqualTo(message));
    }

    [Test]
    public void Shrink_TakesLittleTime()
    {
        var world = new World(9);
        byte[][] messages = Enumerable.Range(0, 400).Select(_ => world.Message()).ToArray();
        RecordMemory here = new();
        RecordMemory there = new();
        Stopwatch clock = new();
        double shrink = 0d;
        foreach (byte[] message in messages)
        {
            clock.Restart();
            byte[] changes = here.Shrink(message);
            uint check = Packing.Check(message);
            here.Commit();
            shrink += clock.Elapsed.TotalMilliseconds;
            there.Expand(changes, message.Length, check);
            there.Commit();
        }

        TestContext.Out.WriteLine($"{shrink / messages.Length:0.000} ms for {messages.Average(one => one.Length):0} " +
                                  $"bytes");
        Assert.That(shrink / messages.Length, Is.LessThan(2d));
    }

    [Test]
    public void Unused_IsForgotten()
    {
        var world = new World(8);
        RecordMemory memory = new();
        memory.Shrink(world.Message());
        memory.Commit();
        Assert.That(memory.Known, Is.Not.Empty);
        byte[] empty = World.Pack(new List<byte[]>());
        for (int i = 0; i < RecordMemory.KeptMessages + 100; i++)
        {
            memory.Shrink(empty);
            memory.Commit();
        }

        Assert.That(memory.Known, Is.Empty);
    }

    private static bool Go(RecordLine here, RecordLine there, byte[] message)
    {
        byte[] changes = here.Memory.Shrink(message);
        here.Memory.Commit();
        bool right = there.Follow(here.Start) &&
                     there.Memory.Expand(changes, message.Length, Packing.Check(message)) != null;
        if (right)
        {
            there.Memory.Commit();
        }

        return right;
    }

    // records that move, and sometimes get a new, longer or shorter field
    private sealed class World
    {
        private readonly byte[][] _fields;
        private readonly Random _random;
        private uint _version;

        internal World(int seed)
        {
            _random = new Random(seed);
            _fields = Enumerable.Range(0, 200).Select(_ => Bytes(_random.Next(40, 600))).ToArray();
        }

        internal byte[] Message()
        {
            var records = new List<byte[]>();
            foreach (int number in Enumerable.Range(0, 200).OrderBy(_ => _random.Next()).Take(_random.Next(1, 30)))
            {
                Change(number);
                using var stream = new MemoryStream();
                using var to = new BinaryWriter(stream);
                to.Write(987654321L + number % 3);
                to.Write((uint)number + 1u);
                to.Write((ushort)3);
                to.Write(++_version);
                to.Write(987654321L);
                to.Write((float)(100d + _random.NextDouble()));
                to.Write(30f);
                to.Write((float)(200d + _random.NextDouble()));
                to.Write(_fields[number].Length);
                to.Write(_fields[number]);
                records.Add(stream.ToArray());
            }

            return Pack(records);
        }

        internal static byte[] Pack(List<byte[]> records)
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write(2);
            to.Write(new byte[24]);
            records.ForEach(to.Write);
            to.Write(0L);
            to.Write(0u);
            return stream.ToArray();
        }

        private void Change(int number)
        {
            byte[] fields = _fields[number];
            if (_random.Next(20) == 0)
            {
                int place = _random.Next(fields.Length);
                _fields[number] = fields.Take(place).Concat(Bytes(_random.Next(1, 30)))
                    .Concat(fields.Skip(place + _random.Next(20))).ToArray();
            }
            else
            {
                Bytes(4).CopyTo(fields, _random.Next(fields.Length - 4));
            }
        }

        private byte[] Bytes(int count)
        {
            byte[] bytes = new byte[count];
            _random.NextBytes(bytes);
            return bytes;
        }
    }
}
