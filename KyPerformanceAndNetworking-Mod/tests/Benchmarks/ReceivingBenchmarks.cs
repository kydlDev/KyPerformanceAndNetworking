// ReceivingBenchmarks.cs - BenchmarkDotNet benchmarks of what a message with records costs on both sides (NET-09, 28).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// What a message with records costs on both sides, and who gets the next records in a base of 100,000. A PC that walks
/// through such a base gets about 55 messages in a second.
[MemoryDiagnoser]
public class ReceivingBenchmarks : IRecordView<ReceivingBenchmarks.Record>
{
    private const int Records = 100000;
    private const int PerMessage = 60;
    private const int FieldBytes = 180;
    private const int FixedBytes = 26;
    private const int Enough = 1000;

    private readonly NearCells<Record> _cells = new(EqualityComparer<Record>.Default);
    private readonly List<Record> _into = new();
    private readonly RecordMemory _receiver = new();
    private readonly RecordMemory _sender = new();
    private uint _check;
    private byte[] _first;
    private uint _firstCheck;
    private byte[] _packed;
    private Record[] _records;
    private byte[] _second;
    private uint _secondCheck;
    private byte[] _toFirst;
    private byte[] _toSecond;

    private int PlainBytes { get; set; }

    public bool Owes(Record record)
    {
        return true;
    }

    public uint ZoneOf(Record record)
    {
        return 0u;
    }

    public bool IsSeenFromFar(Record record)
    {
        return false;
    }

    // a public class cannot show the internal answer in its signature
    (SendClass Kind, float Value) IRecordView<Record>.Rank(Record record)
    {
        return (SendClass.World, record.Distance);
    }

    public (int East, int North) CellOf(Record record)
    {
        return record.Cell;
    }

    public int Ring((int East, int North) cell)
    {
        return Math.Max(Math.Abs(cell.East), Math.Abs(cell.North));
    }

    public bool GoesFirst(Record record)
    {
        return false;
    }

    public void Walk(uint zone, List<Record> all)
    {
        all.AddRange(_records);
    }

    [GlobalSetup]
    public void Setup()
    {
        RuleLog.Connect(_ => { }, () => false);
        var random = new Random(20261227);
        _records = Enumerable.Range(0, Records).Select(_ => new Record
        {
            Cell = (random.Next(-12, 13), random.Next(-12, 13)),
            Distance = (float)random.NextDouble() * 200f
        }).ToArray();
        foreach (Record record in _records)
        {
            _cells.Add(record, record.Cell, false);
        }

        byte[][] fields = Enumerable.Range(0, PerMessage).Select(_ => new byte[FixedBytes + FieldBytes]).ToArray();
        foreach (byte[] one in fields)
        {
            random.NextBytes(one);
        }

        _first = Message(fields);
        foreach (byte[] one in fields)
        {
            one[random.Next(FixedBytes, one.Length)]++;
        }

        _second = Message(fields);
        _firstCheck = Packing.Check(_first);
        _secondCheck = Packing.Check(_second);
        var other = new RecordMemory();
        other.Shrink(_first);
        other.Commit();
        _toSecond = other.Shrink(_second);
        other.Commit();
        _toFirst = other.Shrink(_first);
        _sender.Shrink(_first);
        _sender.Commit();
        _receiver.Expand(new RecordMemory().Shrink(_first), _first.Length, _firstCheck);
        _receiver.Commit();
        byte[] plain = Enumerable.Range(0, 40).SelectMany(_ => fields[0]).ToArray();
        _packed = Packing.Pack(plain);
        _check = Packing.Check(plain);
        PlainBytes = plain.Length;
    }

    // Runs: every frame at the most. Two messages with 60 records each, of which a byte or two changed
    [Benchmark]
    public int TwoMessages_Sent()
    {
        int bytes = _sender.Shrink(_second).Length;
        _sender.Commit();
        bytes += _sender.Shrink(_first).Length;
        _sender.Commit();
        return bytes;
    }

    // Runs: every frame at the most. The same two on the other side
    [Benchmark]
    public int TwoMessages_Received()
    {
        int bytes = _receiver.Expand(_toSecond, _second.Length, _secondCheck).Length;
        _receiver.Commit();
        bytes += _receiver.Expand(_toFirst, _first.Length, _firstCheck).Length;
        _receiver.Commit();
        return bytes;
    }

    // Runs: every frame at the most. A pack of 8 KB is opened and checked
    [Benchmark]
    public int OnePack_Opened()
    {
        return Packing.TryUnpack(_packed, PlainBytes, _check, out byte[] data) ? data.Length : 0;
    }

    // Runs: every frame at the most, 20 times a second and player. The nearest cells of 100,000 records
    [Benchmark]
    public int NearestCells_OneTurn()
    {
        _into.Clear();
        _cells.Collect(Enough, Ring, Owes, _into);
        return _into.Count;
    }

    // Runs: key press (its budget; about once in 100 packets). The short list is made again from 100,000 records
    [Benchmark]
    public int ShortList_MadeAgain()
    {
        var list = new ShortList<Record>(EqualityComparer<Record>.Default);
        list.Renew(_records, this, false);
        _into.Clear();
        list.Take(Owes, _into);
        return _into.Count;
    }

    private static byte[] Message(byte[][] fields)
    {
        using var stream = new MemoryStream();
        using var to = new BinaryWriter(stream);
        to.Write(0);
        for (int i = 0; i < fields.Length; i++)
        {
            to.Write(77L);
            to.Write((uint)i + 1u);
            to.Write(fields[i], 0, FixedBytes);
            to.Write(FieldBytes);
            to.Write(fields[i], FixedBytes, FieldBytes);
        }

        to.Write(0L);
        to.Write(0u);
        return stream.ToArray();
    }

    public sealed class Record
    {
        internal (int East, int North) Cell { get; set; }

        internal float Distance { get; set; }
    }
}
