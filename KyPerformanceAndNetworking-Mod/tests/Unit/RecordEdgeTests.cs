// RecordEdgeTests.cs - unit tests: the memory of sent records, message by message (NET-09).

using System;
using System.IO;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RecordEdgeTests
{
    private const int Before = 30;

    [Test]
    public void AMessageWithoutRecords_GoesThrough()
    {
        var memory = new RecordMemory();
        byte[] empty = Message();
        Assert.That(empty, Has.Length.EqualTo(16));
        Assert.That(memory.Shrink(empty), Is.EqualTo(empty));
        Assert.That(new RecordMemory().Expand(empty, empty.Length, Packing.Check(empty)), Is.EqualTo(empty));
    }

    /// Records of the world itself have no player, and one can have no fields.
    [TestCase(0L, 5u, 0)]
    [TestCase(7L, 0u, 3)]
    public void AnyRecord_IsUnderstoodByTheOtherSide(long user, uint id, int fields)
    {
        var here = new RecordMemory();
        var there = new RecordMemory();
        for (int turn = 0; turn < 3; turn++)
        {
            byte[] message = Message((user, id, fields));
            message[20] = (byte)turn;
            byte[] small = here.Shrink(message);
            Assert.That(small, Is.Not.Null);
            here.Commit();
            Assert.That(there.Expand(small, message.Length, Packing.Check(message)), Is.EqualTo(message));
            there.Commit();
            Assert.That(here.Known, Is.EqualTo(new[] { (user, id) }));
            Assert.That(there.Known, Is.EqualTo(new[] { (user, id) }));
        }
    }

    [Test]
    public void ABrokenMessage_IsLeftAsItIs()
    {
        byte[] whole = Message((1L, 1u, 5));
        for (int length = 0; length < whole.Length; length++)
        {
            Assert.That(new RecordMemory().Shrink(whole.Take(length).ToArray()), Is.Null, $"{length} bytes");
        }

        byte[] noFields = Message((1L, 1u, 5));
        BitConverter.GetBytes(-5).CopyTo(noFields, 4 + 12 + Before - 4);
        Assert.That(new RecordMemory().Shrink(noFields), Is.Null);

        // a count below zero, although what follows would look like a record
        byte[] noCount = new byte[Before + 24];
        BitConverter.GetBytes(-1).CopyTo(noCount, 0);
        Assert.That(new RecordMemory().Shrink(noCount), Is.Null);
    }

    [Test]
    public void OldRecords_AreForgotten_AfterTheirTime()
    {
        const int last = 640;
        var memory = new RecordMemory();
        for (int message = 1; message <= last; message++)
        {
            Send(memory, Turn(message, last), 5);
            if (message == last - 1)
            {
                Assert.That(memory.Known, Does.Contain((1L, 1u)));
            }
        }

        Assert.That(memory.Known, Does.Not.Contain((1L, 1u)));
        Assert.That(memory.Known, Does.Contain((1L, 2u)), "exactly as old as the limit");
    }

    [Test]
    public void ALongRecord_IsNotRemembered()
    {
        const int fields = RecordMemory.LongestRecord - Before;
        var memory = new RecordMemory();
        Send(memory, 1u, fields);
        Assert.That(memory.Known, Is.EqualTo(new[] { (1L, 1u) }));
        Send(memory, 1u, fields + 1);
        Assert.That(memory.Known, Is.Empty);
    }

    [Test]
    public void TooMuch_BeginsAgain()
    {
        const int fits = RecordMemory.MostBytes / RecordMemory.LongestRecord;
        var memory = new RecordMemory();
        for (uint id = 1; id <= fits; id++)
        {
            Send(memory, id, RecordMemory.LongestRecord - Before);
        }

        Assert.That(memory.Known.Count, Is.EqualTo(fits));
        Send(memory, fits + 1, RecordMemory.LongestRecord - Before);
        Assert.That(memory.Known, Is.Empty);
    }

    [Test]
    public void ARecordThatGrowsAndShrinks_TakesItsPlaceOnlyOnce()
    {
        var memory = new RecordMemory();
        for (int turn = 0; turn < 600; turn++)
        {
            Send(memory, 1u, 16000 + turn % 2);
            Assert.That(memory.Known.Count, Is.EqualTo(1), $"turn {turn}");
        }
    }

    [Test]
    public void Clear_ForgetsTheMessageOnItsWay()
    {
        var memory = new RecordMemory();
        memory.Shrink(Message((1L, 1u, 5)));
        memory.Clear();
        memory.Commit();
        Assert.That(memory.Known, Is.Empty);
    }

    [Test]
    public void Line_StartsAgain_WithAnEmptyMemory()
    {
        var line = new RecordLine();
        Send(line.Memory, 1u, 5);
        line.Break();
        Assert.That(line.Memory.Known, Is.Empty);
        Send(line.Memory, 1u, 5);
        Assert.That(line.Follow(4), Is.True);
        Assert.That(line.Memory.Known, Is.Empty);
        Assert.That(line.Restart(4), Is.True);
        Assert.That(line.Start, Is.EqualTo(5));
    }

    private static uint Turn(int message, int last)
    {
        // the first record goes once, the second for the last time when it is exactly old enough at the end
        uint id = message == 1 ? 1u : 3u;
        return message == last - RecordMemory.KeptMessages ? 2u : id;
    }

    private static void Send(RecordMemory memory, uint id, int fields)
    {
        Assert.That(memory.Shrink(Message((1L, id, fields))), Is.Not.Null);
        memory.Commit();
    }

    /// A message as the game makes it: no forgotten records, then each record, then an empty number as the end.
    private static byte[] Message(params (long User, uint Id, int Fields)[] records)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(0);
        foreach ((long user, uint id, int fields) in records)
        {
            writer.Write(user);
            writer.Write(id);
            writer.Write(new byte[Before - 4]);
            writer.Write(fields);
            writer.Write(Enumerable.Range(0, fields).Select(i => (byte)i).ToArray());
        }

        writer.Write(0L);
        writer.Write(0u);
        writer.Flush();
        return stream.ToArray();
    }
}
