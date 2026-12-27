// SendingBenchmarks.cs - BenchmarkDotNet benchmarks of what runs for every player in every send turn (NET-05 to 10).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BenchmarkDotNet.Attributes;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Movement.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Benchmarks;

/// What runs for every player in every send turn, 20 times a second, and for every resting thing in every physics step.
/// The debug log is connected as in the game, once off (what a player has) and once on.
[MemoryDiagnoser]
public class SendingBenchmarks : IRecordView<SendingBenchmarks.Record>
{
    private const int Records = 10000;
    private const int Zones = 49;
    private const int Changes = 100;

    private readonly List<Record> _far = new();
    private readonly NearestFew<Record> _few = new(200);
    private readonly ZoneLogs<Record> _logs = new();
    private readonly List<Record> _near = new();
    private readonly Queue<Record> _queue = new();
    private readonly RestState _rest = new();
    private readonly MemoryStream _stream = new(new byte[4096]);
    private byte[] _message;
    private byte[] _new;
    private byte[] _old;
    private OwedRecords<Record> _owed;
    private int _place;
    private Record[] _records;

    [Params(false, true)] public bool DebugLog { get; set; }

    public bool Owes(Record record)
    {
        return record.Changed;
    }

    public uint ZoneOf(Record record)
    {
        return record.Zone;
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
        return ((int)record.Distance / 16, 0);
    }

    public int Ring((int East, int North) cell)
    {
        return cell.East;
    }

    public bool GoesFirst(Record record)
    {
        return false;
    }

    public void Walk(uint zone, List<Record> all)
    {
        all.AddRange(_records.Where(record => record.Zone == zone));
    }

    [GlobalSetup]
    public void Setup()
    {
        bool on = DebugLog;
        RuleLog.Connect(_ => { }, () => on);
        var random = new Random(20261225);
        _records = Enumerable.Range(0, Records).Select(_ => new Record
        {
            Zone = (uint)random.Next(Zones),
            Distance = (float)random.NextDouble() * 200f
        }).ToArray();
        _owed = new OwedRecords<Record>(_logs);
        _owed.Surround(Enumerable.Range(0, Zones).ToDictionary(zone => (uint)zone, _ => true));
        _owed.Collect(this, _near, _far);
        _old = new byte[300];
        random.NextBytes(_old);
        _new = _old.ToArray();
        for (int i = 40; i < 52; i++)
        {
            _new[i]++;
        }

        _message = Enumerable.Range(0, 40).SelectMany(i => i % 2 == 0 ? _old : _new).ToArray();
        _rest.Note(1u, 1u, (1f, 2f, 3f), (0f, 0f, 0f, 1f), 1, true);
    }

    // Runs: every frame at the most, 20 times a second and player. 100 of 10,000 records changed
    [Benchmark]
    public int SendList_OneTurn()
    {
        for (int i = 0; i < Changes; i++)
        {
            Record record = _records[_place++ % Records];
            record.Changed = true;
            _logs.Note(record.Zone, record);
        }

        _near.Clear();
        _far.Clear();
        _owed.Collect(this, _near, _far);
        int found = _near.Count;
        foreach (Record record in _near)
        {
            record.Changed = false;
        }

        return found;
    }

    // Runs: key press (its budget; when somebody arrives and is owed everything around him)
    [Benchmark]
    public int NearestFirst_AllRecords()
    {
        foreach (Record record in _records)
        {
            _few.Add(record, record.Distance, out _);
        }

        _queue.Clear();
        _few.MoveTo(_queue);
        return _queue.Count;
    }

    // Runs: every frame, for every record that is sent
    [Benchmark]
    public long OneRecord_OnlyItsChanges()
    {
        _stream.Position = 0;
        ChangedBytes.Write(_old, _new, 0, _new.Length, new BinaryWriter(_stream));
        return _stream.Position;
    }

    // Runs: every frame at the most, for every large message
    [Benchmark]
    public int OneMessage_Packed()
    {
        return Packing.Pack(_message)?.Length ?? 0;
    }

    // Runs: loaded object, 50 times a second for every thing of others that rests
    [Benchmark]
    public bool OneRestingThing()
    {
        return _rest.IsStill(1u, 1u, (1f, 2f, 3f), (0f, 0f, 0f, 1f));
    }

    public sealed class Record
    {
        internal bool Changed { get; set; }

        internal float Distance { get; set; }

        internal uint Zone { get; set; }
    }
}
