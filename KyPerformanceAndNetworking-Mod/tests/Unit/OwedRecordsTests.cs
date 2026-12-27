// OwedRecordsTests.cs - unit tests: the short way finds exactly what a look at every record finds (FND-01, NET-06).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class OwedRecordsTests
{
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void Collect_FindsExactlyWhatALookAtEveryRecordFinds(int seed)
    {
        var world = new World(seed);
        for (int turn = 0; turn < 1000; turn++)
        {
            world.Change();
            foreach (Player player in world.Players)
            {
                player.Turn();
            }
        }

        TestContext.Out.WriteLine($"records looked at: {world.Players.Sum(player => player.Looked)}, a look at every " +
                                  $"record: {world.Players.Sum(player => player.All)}");
        Assert.That(world.Players.Sum(player => player.Looked),
            Is.LessThan(world.Players.Sum(player => player.All) / 4));
    }

    [Test]
    public void Check_RepairsAMissedChange()
    {
        var world = new World(1);
        Player player = world.Players[0];
        player.Turn();
        player.GetEverything();
        Assert.That(player.Collect().Near, Is.Empty);
        Item silent = world.Items.First(item => player.Around.ContainsKey(item.Zone) && player.Around[item.Zone]);
        silent.Revision++;
        Assert.That(player.Collect().Near, Does.Not.Contain(silent));
        Assert.That(player.Owed.Check(player, player.Owed.Zones), Is.EqualTo(1));
        Assert.That(player.Collect().Near, Does.Contain(silent));
        Assert.That(player.Owed.Check(player, player.Owed.Zones), Is.Zero);
    }

    [Test]
    public void Leave_NobodyWatchesAnyZone()
    {
        var world = new World(1);
        world.Players.ForEach(player => player.Turn());
        Assert.That(world.Logs.Watched, Is.GreaterThan(0));
        world.Players.ForEach(player => player.Owed.Leave());
        Assert.That(world.Logs.Watched, Is.Zero);
        Assert.That(world.Logs.Note(5u, world.Items[0]), Is.False);
    }

    [TestCase(ZoneLog<int>.Remembered, true)]
    [TestCase(ZoneLog<int>.Remembered + 1, false)]
    public void ZoneLog_KnowsWhenItForgotSomething(int changes, bool covered)
    {
        var log = new ZoneLog<int>();
        for (int i = 0; i < changes; i++)
        {
            log.Note(i);
        }

        var read = new List<int>();
        Assert.That(log.Read(0L, read), Is.EqualTo(covered));
        Assert.That(read, Is.EqualTo(Enumerable.Range(0, covered ? changes : 0)));
        read.Clear();
        Assert.That(log.Read(changes - 2, read), Is.True);
        Assert.That(read, Is.EqualTo(new[] { changes - 2, changes - 1 }));
        Assert.That(log.Read(-1L, read), Is.False);
    }

    private sealed class Item
    {
        internal uint Zone { get; set; }

        internal int Revision { get; set; }

        internal bool Far { get; set; }

        internal bool Gone { get; set; }
    }

    private sealed class World
    {
        internal const int Width = 12;
        private readonly Random _random;

        internal World(int seed)
        {
            _random = new Random(seed);
            for (int i = 0; i < 1500; i++)
            {
                Items.Add(new Item { Zone = AnyZone(), Far = _random.Next(10) == 0, Revision = 1 });
            }

            Players = Enumerable.Range(0, 3).Select(_ => new Player(this)).ToList();
        }

        internal ZoneLogs<Item> Logs { get; } = new();

        internal List<Item> Items { get; } = new();

        internal List<Player> Players { get; }

        internal uint AnyZone()
        {
            return (uint)_random.Next(Width * Width);
        }

        internal int Next(int below)
        {
            return _random.Next(below);
        }

        internal void Change()
        {
            // now and then so much at once that a zone cannot remember it
            int changes = _random.Next(400) == 0 ? 3000 : _random.Next(6);
            uint busy = AnyZone();
            for (int i = 0; i < changes; i++)
            {
                Item item = Items[_random.Next(Items.Count)];
                switch (_random.Next(changes > 100 ? 40 : 8))
                {
                    case 0:
                        // moved: the old zone hears nothing, as in the game
                        item.Zone = changes > 100 ? busy : AnyZone();
                        break;
                    case 1:
                        // destroyed, and its object is used again for another record
                        item.Gone = !item.Gone;
                        item.Revision += 5;
                        break;
                    default:
                        item.Revision++;
                        break;
                }

                Logs.Note(item.Zone, item);
            }
        }
    }

    private sealed class Player : IRecordView<Item>
    {
        private readonly Dictionary<Item, int> _has = new();
        private readonly World _world;
        private uint _zone;

        internal Player(World world)
        {
            _world = world;
            _zone = world.AnyZone();
            Owed = new OwedRecords<Item>(world.Logs);
        }

        internal OwedRecords<Item> Owed { get; }

        internal long Looked { get; private set; }

        internal long All { get; private set; }

        internal Dictionary<uint, bool> Around { get; private set; } = new();

        public bool Owes(Item record)
        {
            Looked++;
            return ReallyOwes(record);
        }

        public uint ZoneOf(Item record)
        {
            return record.Zone;
        }

        public bool IsSeenFromFar(Item record)
        {
            return record.Far;
        }

        public (SendClass Kind, float Value) Rank(Item record)
        {
            return (record.Far ? SendClass.Scenery : SendClass.World, record.Zone);
        }

        public (int East, int North) CellOf(Item record)
        {
            return ((int)record.Zone, 0);
        }

        public int Ring((int East, int North) cell)
        {
            return cell.East;
        }

        public bool GoesFirst(Item record)
        {
            return record.Far;
        }

        public void Walk(uint zone, List<Item> all)
        {
            all.AddRange(_world.Items.Where(item => item.Zone == zone));
        }

        internal void Turn()
        {
            if (Around.Count == 0 || _world.Next(60) == 0)
            {
                Move();
            }

            (List<Item> near, List<Item> far) = Collect();
            All += _world.Items.Count(item => Around.ContainsKey(item.Zone));
            Assert.That(near, Is.EquivalentTo(_world.Items.Where(item => IsIn(item, true) && ReallyOwes(item))));
            Assert.That(far, Is.EquivalentTo(_world.Items.Where(item => IsIn(item, false) && item.Far &&
                                                                        ReallyOwes(item))));
            foreach (Item sent in near.Concat(far).Take(15))
            {
                _has[sent] = sent.Revision;
            }
        }

        internal void GetEverything()
        {
            _world.Items.ForEach(item => _has[item] = item.Revision);
        }

        internal (List<Item> Near, List<Item> Far) Collect()
        {
            var near = new List<Item>();
            var far = new List<Item>();
            Owed.Collect(this, near, far);
            return (near, far);
        }

        private bool IsIn(Item item, bool near)
        {
            return Around.TryGetValue(item.Zone, out bool isNear) && isNear == near;
        }

        private bool ReallyOwes(Item item)
        {
            return !item.Gone && (!_has.TryGetValue(item, out int has) || has < item.Revision);
        }

        private void Move()
        {
            _zone = _world.Next(20) == 0 ? _world.AnyZone() : (_zone + 1u) % (World.Width * World.Width);
            int x = (int)_zone % World.Width;
            int y = (int)_zone / World.Width;
            Around = Enumerable.Range(0, World.Width * World.Width)
                .Select(zone => (Zone: (uint)zone, Steps: Math.Max(Math.Abs(zone % World.Width - x),
                    Math.Abs(zone / World.Width - y)))).Where(zone => zone.Steps <= 3)
                .ToDictionary(zone => zone.Zone, zone => zone.Steps <= 2);
            Owed.Surround(Around);
        }
    }
}
