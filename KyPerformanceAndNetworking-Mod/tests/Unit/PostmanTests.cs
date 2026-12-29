// PostmanTests.cs - unit tests: with owners that change all the time, no message is lost and none counts twice
// (OWN-06).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PostmanTests
{
    private const long Server = 1L;

    [TestCase(1, true)]
    [TestCase(2, true)]
    [TestCase(3, true)]
    [TestCase(4, false, TestName = "Hits_OnlyTheServerHasTheMod")]
    public void Hits_NoneIsLost_NoneCountsTwice(int seed, bool everybody)
    {
        var world = new World(seed, everybody ? Mods.Everybody : Mods.ServerOnly);
        world.Run(10000);
        TestContext.Out.WriteLine($"changes of owner {world.Changes}, hits {world.Sent}, counted " +
                                  $"{world.Counted.Count}, given up {world.GivenUp}, still waiting " +
                                  $"{world.StillWaiting}");
        Assert.That(world.Counted.Count, Is.EqualTo(world.Sent));
        Assert.That(world.Counted.Distinct().Count(), Is.EqualTo(world.Sent));
        Assert.That(world.GivenUp, Is.Zero);
    }

    [Test]
    public void Hits_InTheGameItself_GetLost()
    {
        var world = new World(1, Mods.Nobody);
        world.Run(10000);
        TestContext.Out.WriteLine($"the game itself: of {world.Sent} hits {world.Counted.Count} counted");
        Assert.That(world.Counted.Count, Is.LessThan(world.Sent));
    }

    [Test]
    public void Items_WhenNobodyComes_AreGivenBackOnce()
    {
        var world = new World(1, Mods.Everybody) { NoOwners = true };
        world.Hit(2);
        world.Wait(40d);
        Assert.That(world.Counted, Is.Empty);
        Assert.That(world.GivenUp, Is.EqualTo(1));
    }

    [Test]
    public void OnlyOnce_ForgetsAfterAWhile()
    {
        var once = new OnlyOnce();
        Assert.That(once.IsNew(5L, 0d), Is.True);
        Assert.That(once.IsNew(5L, 30d), Is.False);
        Assert.That(once.IsNew(5L, 90.1d), Is.True);
        Assert.That(once.Count, Is.EqualTo(1));
    }

    [Test]
    public void OwnerMessages_EachHasOnePatience()
    {
        Assert.That(OwnerMessages.All["RPC_Damage"], Is.EqualTo(OwnerMessages.Action));
        Assert.That(OwnerMessages.All["RPC_AddOre"], Is.EqualTo(OwnerMessages.Item));
        Assert.That(OwnerMessages.All["RPC_RequestOpen"], Is.EqualTo(OwnerMessages.Request));
        Assert.That(OwnerMessages.All.Values.Max(), Is.LessThan(OnlyOnce.Seconds));
    }

    [TestCase(false, false, false, true)]
    [TestCase(false, true, true, true)]
    [TestCase(true, true, false, true)]
    [TestCase(true, true, true, false)]
    [TestCase(true, false, false, false)]
    public void HitRules_Counts(bool victimIsPlayer, bool known, bool attackerIsPlayer, bool expected)
    {
        Assert.That(HitRules.Counts(victimIsPlayer, known, attackerIsPlayer), Is.EqualTo(expected));
    }

    private enum Mods
    {
        Nobody,
        ServerOnly,
        Everybody
    }

    /// A server and four players. Everything between two of them arrives in the order it was sent, as in the game.
    private sealed class World
    {
        private const double Step = 0.01d;
        private const int Players = 4;
        private const int Objects = 5;
        private readonly Queue<(double At, Action Do)>[] _lines = new Queue<(double At, Action Do)>[Players * 2];
        private readonly Mods _mods;
        private readonly List<Pc> _pcs = new();
        private readonly Random _random;
        private long _number;

        internal World(int seed, Mods mods)
        {
            _random = new Random(seed);
            _mods = mods;
            for (int i = 0; i < _lines.Length; i++)
            {
                _lines[i] = new Queue<(double At, Action Do)>();
            }

            for (long id = Server; id <= Server + Players; id++)
            {
                _pcs.Add(new Pc(this, id));
            }
        }

        internal double Now { get; private set; }

        internal bool NoOwners { get; set; }

        internal int Sent { get; private set; }

        internal int Changes { get; private set; }

        internal int GivenUp { get; set; }

        internal List<long> Counted { get; } = new();

        internal Pc ServerPc => _pcs[0];

        internal int StillWaiting => _pcs.Sum(pc => pc.Postman.Waiting);

        internal bool HasMod(long pc)
        {
            return _mods == Mods.Everybody || (_mods == Mods.ServerOnly && pc == Server);
        }

        internal Pc At(long id)
        {
            return _pcs[(int)(id - Server)];
        }

        internal void Run(int hits)
        {
            while (Sent < hits)
            {
                if (_random.Next(8) == 0)
                {
                    ChangeOwner();
                }

                Hit(Server + _random.Next(Players + 1));
                Wait(Step);
            }

            // everybody gets his last messages
            Wait(10d);
        }

        internal void Wait(double seconds)
        {
            for (double end = Now + seconds; Now < end; Now += Step)
            {
                Arrive();
                foreach (Pc pc in _pcs.Where(pc => HasMod(pc.Self)))
                {
                    pc.Postman.Round(Now);
                }

                FindOwners();
            }
        }

        private void Arrive()
        {
            foreach (Queue<(double At, Action Do)> line in _lines)
            {
                while (line.Count > 0 && line.Peek().At <= Now)
                {
                    line.Dequeue().Do();
                }
            }
        }

        // somebody always takes care in the end: the game looks every two seconds
        private void FindOwners()
        {
            for (int thing = 0; thing < Objects && !NoOwners; thing++)
            {
                if (ServerPc.Owners[thing] == 0L && _random.Next(100) == 0)
                {
                    Give(thing, Server + _random.Next(Players + 1));
                }
            }
        }

        internal void Hit(long from)
        {
            _number++;
            Sent++;
            Pc pc = At(from);
            int thing = _random.Next(Objects);
            var letter = new Letter<long, int>
            {
                Content = _number,
                Id = _number,
                About = thing,
                Patience = NoOwners ? OwnerMessages.Item : 3d
            };
            if (!HasMod(from) || !pc.Postman.Leaves(letter, Now))
            {
                long owner = pc.Owners[thing];
                if (owner == from)
                {
                    pc.Act(letter);
                }
                else
                {
                    // the game sends to everybody when nobody is the owner, and that includes itself
                    pc.ActOnOwnCopy(letter, owner);
                    pc.Send(letter, owner);
                }
            }
        }

        /// From one PC to another that is connected to it: the server and a player.
        internal void Put(long from, long to, Action arrive)
        {
            int player = (int)(from == Server ? to : from) - (int)Server - 1;
            Queue<(double At, Action Do)> line = _lines[player * 2 + (from == Server ? 0 : 1)];
            double delay = 0.02d + 0.03d * player + _random.NextDouble() * 0.02d;
            line.Enqueue((Math.Max(Now + delay, line.Count == 0 ? 0d : line.Last().At), arrive));
        }

        internal void Find(int thing)
        {
            if (!NoOwners)
            {
                Give(thing, Server + _random.Next(Players + 1));
            }
        }

        private void ChangeOwner()
        {
            int thing = _random.Next(Objects);
            Give(thing, _random.Next(6) == 0 ? 0L : Server + _random.Next(Players + 1));
        }

        private void Give(int thing, long owner)
        {
            Changes++;
            ServerPc.Owners[thing] = owner;
            foreach (Pc pc in _pcs)
            {
                pc.Told[thing] = pc.Self == Server;
                Tell(thing, pc.Self, _random.NextDouble() * 0.2d);
            }
        }

        /// The new owner is told at the player's next turn, not at once.
        private void Tell(int thing, long player, double wait)
        {
            double at = Now + wait;
            if (player != Server)
            {
                At(player).News.Add((at, thing));
            }
        }
    }

    private sealed class Pc : IPost<long, int>
    {
        private readonly World _world;

        internal Pc(World world, long id)
        {
            _world = world;
            Self = id;
            Postman = new Postman<long, int>(this);
        }

        internal long[] Owners { get; } = new long[5];

        internal bool[] Told { get; } = new bool[5];

        internal List<(double At, int Thing)> News { get; } = new();

        internal Postman<long, int> Postman { get; }

        public long Self { get; }

        public bool IsServer => Self == Server;

        public bool ServerDelivers => _world.HasMod(Server);

        public long OwnerOf(int about)
        {
            return Owners[about];
        }

        public void FindOwner(int about)
        {
            _world.Find(about);
        }

        public bool IsHere(int about)
        {
            return (int)(_world.Now * 10d + about) % 7 != 0 || !_world.HasMod(Self);
        }

        public bool OwnerKnows(int about, long owner)
        {
            _world.At(owner).HandOutNews(_world.Now);
            return _world.At(owner).Told[about];
        }

        public void TellOwner(int about, long owner)
        {
            _world.At(owner).HandOutNews(double.MaxValue);
        }

        public void Apply(Letter<long, int> letter)
        {
            _world.Counted.Add(letter.Id);
        }

        public void Send(Letter<long, int> letter, long target)
        {
            if (IsServer)
            {
                foreach (long to in Enumerable.Range(2, 4).Select(id => (long)id).Where(id => id == target ||
                             target == 0L))
                {
                    _world.At(to).HandOutNews(_world.Now);
                    Letter<long, int> copy = Copy(letter, target);
                    _world.Put(Server, to, () => _world.At(to).Arrive(copy));
                }
            }
            else
            {
                Letter<long, int> copy = Copy(letter, target);
                _world.Put(Self, Server, () => _world.ServerPc.Pass(copy, target));
            }
        }

        public void GiveUp(Letter<long, int> letter)
        {
            _world.GivenUp++;
        }

        internal void Act(Letter<long, int> letter)
        {
            if (!_world.HasMod(Self) || Postman.Arrives(letter, _world.Now))
            {
                _world.Counted.Add(letter.Id);
            }
        }

        internal void ActOnOwnCopy(Letter<long, int> letter, long owner)
        {
            if (owner == 0L)
            {
                Arrive(Copy(letter, 0L));
            }
        }

        /// What the server sent about owners goes into the line before anything it sends later.
        private void HandOutNews(double until)
        {
            foreach (int thing in News.Where(news => news.At <= until).Select(news => news.Thing).Distinct().ToList())
            {
                // the game always sends the record as it is now
                long owner = _world.ServerPc.Owners[thing];
                _world.Put(Server, Self, () => Owners[thing] = owner);
                Told[thing] = true;
                News.RemoveAll(news => news.Thing == thing);
            }
        }

        private void Arrive(Letter<long, int> letter)
        {
            if (_world.HasMod(Self))
            {
                // some stations act without asking who the owner is, so only a message for this PC may get through
                if (Postman.Arrives(letter, _world.Now))
                {
                    _world.Counted.Add(letter.Id);
                }
            }
            else if (Owners[letter.About] == Self)
            {
                _world.Counted.Add(letter.Id);
            }
            else
            {
                // the game throws it away
            }
        }

        private void Pass(Letter<long, int> letter, long target)
        {
            letter.CameToMe = false;
            letter.CameToAll = false;
            if (_world.HasMod(Self) && Postman.Passes(letter, target, _world.Now))
            {
                return;
            }

            if (target == Self || target == 0L)
            {
                Arrive(Copy(letter, target));
            }

            if (target != Self)
            {
                Send(letter, target);
            }
        }

        private static Letter<long, int> Copy(Letter<long, int> letter, long target)
        {
            return new Letter<long, int>
            {
                Content = letter.Content,
                Id = letter.Id,
                About = letter.About,
                Patience = letter.Patience,
                CameToAll = target == 0L,
                CameToMe = target != 0L
            };
        }
    }
}
