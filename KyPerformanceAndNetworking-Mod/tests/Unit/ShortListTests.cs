// ShortListTests.cs - unit tests: a whole city arrives completely, with far less looking (NET-28).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ShortListTests
{
    private const int Packet = SendOrder<int>.Sorted;

    [Test]
    public void City_ArrivesCompletely_WithAQuarterOfTheLooks()
    {
        var full = new City(false);
        var few = new City(true);
        int turnsFull = full.SendAll();
        int turnsFew = few.SendAll();
        TestContext.Out.WriteLine($"looks: {full.Looked} always all, {few.Looked} short list; turns {turnsFull} and " +
                                  $"{turnsFew}");
        Assert.That(turnsFew, Is.EqualTo(turnsFull));
        Assert.That(few.Looked, Is.LessThan(full.Looked / 4));
        Assert.That(few.Longest, Is.LessThan(City.Size / 4), "looks of the longest turn after the first ones");
    }

    [Test]
    public void City_NearestGoFirst_AsWithoutTheShortList()
    {
        var full = new City(false);
        var few = new City(true);
        for (int turn = 0; turn < 40; turn++)
        {
            Assert.That(few.Turn(), Is.EqualTo(full.Turn()), $"turn {turn}");
        }
    }

    [Test]
    public void Packet_LooksAtAFewHundredOnly()
    {
        var city = new City(true);
        city.Turn();
        long before = city.Looked;
        for (int turn = 0; turn < 20; turn++)
        {
            city.Turn();
        }

        Assert.That(city.Looked - before, Is.LessThan(20 * 8 * Packet));
    }

    [Test]
    public void Change_OfOneThatWasSent_GoesAgain()
    {
        var city = new City(true);
        int first = city.Turn()[0];
        city.Turn();
        Assert.That(city.Waiting(), Does.Not.Contain(first));
        city.Again(first);
        Assert.That(city.Waiting().Count(number => number == first), Is.EqualTo(1));
    }

    [Test]
    public void Change_IsThereInTheNextTurn()
    {
        var city = new City(true);
        city.Turn();
        city.Turn();
        const int farthest = City.Size - 1;
        Assert.That(city.Waiting(), Does.Not.Contain(farthest));
        city.Change(farthest);
        Assert.That(city.Waiting(), Does.Contain(farthest));
    }

    private sealed class Thing
    {
        internal int Number { get; set; }

        internal bool Sent { get; set; }
    }

    private sealed class City : IRecordView<Thing>
    {
        internal const int Size = 60000;
        private const int Zones = 25;
        private readonly ZoneLogs<Thing> _logs = new();
        private readonly OwedRecords<Thing> _owed;
        private readonly Thing[] _things = Enumerable.Range(0, Size).Select(i => new Thing { Number = i }).ToArray();

        private int _turn;

        internal City(bool shorten)
        {
            _owed = new OwedRecords<Thing>(_logs) { MayShorten = shorten };
            _owed.Surround(Enumerable.Range(0, Zones).ToDictionary(zone => (uint)zone, _ => true));
        }

        internal long Looked { get; private set; }

        internal long Longest { get; private set; }

        public bool Owes(Thing record)
        {
            Looked++;
            return !record.Sent;
        }

        public uint ZoneOf(Thing record)
        {
            return (uint)(record.Number % Zones);
        }

        public bool IsSeenFromFar(Thing record)
        {
            return false;
        }

        public (SendClass Kind, float Value) Rank(Thing record)
        {
            return (SendClass.World, record.Number);
        }

        public (int East, int North) CellOf(Thing record)
        {
            return (record.Number / 500, 0);
        }

        public int Ring((int East, int North) cell)
        {
            return cell.East;
        }

        public bool GoesFirst(Thing record)
        {
            return false;
        }

        public void Walk(uint zone, List<Thing> all)
        {
            all.AddRange(_things.Where(thing => ZoneOf(thing) == zone));
        }

        internal List<int> Waiting()
        {
            var near = new List<Thing>();
            _owed.Collect(this, near, new List<Thing>());
            return near.Select(thing => thing.Number).ToList();
        }

        internal List<int> Turn()
        {
            long before = Looked;
            var packet = Waiting().OrderBy(number => number).Take(Packet).ToList();
            _turn++;
            if (_turn % 8 == 0)
            {
                _owed.Check(this, 1);
            }

            bool counts = _turn > 2 && _things.Count(thing => !thing.Sent) > 5000;
            Longest = counts ? Math.Max(Longest, Looked - before) : Longest;
            packet.ForEach(number => _things[number].Sent = true);
            return packet;
        }

        internal int SendAll()
        {
            int turns = 0;
            while (Turn().Count > 0)
            {
                turns++;
            }

            Assert.That(_things.All(thing => thing.Sent), Is.True);
            return turns;
        }

        internal void Again(int number)
        {
            _things[number].Sent = false;
            Change(number);
        }

        internal void Change(int number)
        {
            _logs.Note(ZoneOf(_things[number]), _things[number]);
        }
    }
}
