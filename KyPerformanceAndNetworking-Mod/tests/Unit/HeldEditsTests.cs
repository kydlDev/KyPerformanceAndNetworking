// HeldEditsTests.cs - unit tests: a change of the server and changes of the owner at the same time, on a slow line,
// with the game's own rules for the numbers (NET-23, FIX-27).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HeldEditsTests
{
    private static readonly (byte Kind, int Hash) Door = (3, 1);

    [Test]
    public void Judge_AnOldValueIsPutBack()
    {
        var held = new HeldEdits<int>();
        held.Note(1, Door, 0, 1, 0d);
        IReadOnlyList<((byte Kind, int Hash) Field, object Value)> back = held.Judge(1, _ => 0);
        Assert.That(back.Single().Value, Is.EqualTo(1));
    }

    [Test]
    public void Judge_AThirdValueIsTheOwnersOwnChange()
    {
        var held = new HeldEdits<int>();
        held.Note(1, Door, 0, 1, 0d);
        Assert.That(held.Judge(1, _ => 7), Is.Empty);
        Assert.That(held.Holds(1), Is.False, "after his own change the field is his again");
    }

    [Test]
    public void Judge_TwoChangesOfTheServer_BothOldValuesAreOld()
    {
        var held = new HeldEdits<int>();
        held.Note(1, Door, 0, 1, 0d);
        held.Note(1, Door, 1, 2, 0d);
        Assert.That(held.Judge(1, _ => 0).Single().Value, Is.EqualTo(2));
        Assert.That(held.Judge(1, _ => 1).Single().Value, Is.EqualTo(2));
    }

    [Test]
    public void Note_AValueThatChangesAllTheTime_KeepsOnlyTheNewestOldValues()
    {
        var held = new HeldEdits<int>();
        const int changes = 5000;
        for (int i = 0; i < changes; i++)
        {
            held.Note(1, Door, i, i + 1, 0d);
        }

        const int oldest = changes - HeldEdits<int>.OldValues;
        Assert.That(held.Judge(1, _ => oldest).Single().Value, Is.EqualTo(changes));
        Assert.That(held.Judge(1, _ => oldest - 1), Is.Empty, "older ones are forgotten");
    }

    [Test]
    public void Judge_BytesAreComparedByContent()
    {
        var held = new HeldEdits<int>();
        held.Note(1, Door, new byte[] { 1, 2 }, new byte[] { 3 }, 0d);
        Assert.That(held.Judge(1, _ => new byte[] { 1, 2 }), Has.Count.EqualTo(1));
        Assert.That(held.Judge(1, _ => new byte[] { 3 }), Is.Empty);
    }

    [Test]
    public void Expire_AfterHalfAMinuteTheOwnerIsRight()
    {
        var held = new HeldEdits<int>();
        held.Note(1, Door, 0, 1, 0d);
        Assert.That(held.Expire(HeldEdits<int>.Seconds - 1d), Is.Zero);
        Assert.That(held.Expire(HeldEdits<int>.Seconds + 1d), Is.EqualTo(1));
        Assert.That(held.Holds(1), Is.False);
    }

    [Test]
    public void Note_NotMoreThanTheLimit()
    {
        var held = new HeldEdits<int>();
        for (int i = 0; i < HeldEdits<int>.Most; i++)
        {
            held.Note(i, Door, 0, 1, 0d);
        }

        Assert.That(held.Note(-1, Door, 0, 1, 0d), Is.False);
        Assert.That(held.Note(0, Door, 1, 2, 0d), Is.True, "a known one goes on");
    }

    [TestCase((ushort)4, (ushort)5, true)]
    [TestCase((ushort)5, (ushort)5, false)]
    [TestCase((ushort)65535, (ushort)2, true)]
    [TestCase((ushort)2, (ushort)65535, false)]
    public void IsOlder_AlsoWhenTheNumberRunsOver(ushort first, ushort second, bool older)
    {
        Assert.That(RevisionRules.IsOlder(first, second), Is.EqualTo(older));
    }

    [Test]
    public void Echo_TheAnswerToALaterSign()
    {
        var signs = new Echoes<int>();
        signs.Sent(1);
        long mine = signs.Sent(1);
        signs.Back(1);
        Assert.That(signs.IsBack(1, mine), Is.False, "that was the answer to the one before");
        signs.Back(1);
        Assert.That(signs.IsBack(1, mine), Is.True);
    }

    // the owner changes his own value now and then (a chest, a sign) or all the time (a creature that walks)
    [TestCase(1.5d, 0.06d)]
    [TestCase(1.5d, 0.3d)]
    [TestCase(0.05d, 0.06d)]
    [TestCase(0.05d, 0.3d)]
    public void Model_NoChangeOfTheServerIsLost(double ownerEvery, double delay)
    {
        (int game, int gameOwner) = Run(ownerEvery, delay, Way.Game);
        (int ours, int oursOwner) = Run(ownerEvery, delay, Way.HoldAndPutBack);
        (int direct, int directOwner) = Run(ownerEvery, delay, Way.AskOwner);
        TestContext.Out.WriteLine($"owner every {ownerEvery}s, {delay * 1000:0} ms: lost changes of the server " +
                                  $"{game} -> {ours} / {direct}, of the owner {gameOwner} -> {oursOwner} / " +
                                  $"{directOwner}");
        Assert.That(ours, Is.Zero);
        Assert.That(direct, Is.Zero);
        Assert.That(directOwner, Is.LessThanOrEqualTo(gameOwner));
    }

    // every edit is a world of its own: some seconds of changes by the owner, one change by the server in between
    private static (int LostServer, int LostOwner) Run(double ownerEvery, double delay, Way way)
    {
        var random = new Random(7);
        int server = 0;
        int owner = 0;
        for (int i = 0; i < 1000; i++)
        {
            (bool serverLost, bool ownerLost) = new Model(random, ownerEvery, delay, way).Play();
            server += serverLost ? 1 : 0;
            owner += ownerLost ? 1 : 0;
        }

        return (server, owner);
    }

    private enum Way
    {
        Game,
        HoldAndPutBack,
        AskOwner
    }

    private sealed class Side
    {
        internal uint OtherHas;
        internal int Owners;
        internal uint Revision = 1u;
        internal int Servers;
    }

    private sealed class Model
    {
        private const double Turn = 0.05d;
        private readonly double _delay;
        private readonly HeldEdits<int> _held = new();
        private readonly Side _here = new() { OtherHas = 1u };
        private readonly double _ownerEvery;
        private readonly Random _random;
        private readonly Echoes<int> _signs = new();
        private readonly Side _there = new() { OtherHas = 1u };
        private readonly List<(double At, Action Do)> _toOwner = new();
        private readonly List<(double At, Action Do)> _toServer = new();
        private readonly Way _way;
        private int _ownerChanges;

        internal Model(Random random, double ownerEvery, double delay, Way way)
        {
            _random = random;
            _ownerEvery = ownerEvery;
            _delay = delay;
            _way = way;
        }

        internal (bool ServerLost, bool OwnerLost) Play()
        {
            double edit = 1d + _random.NextDouble();
            double next = _random.NextDouble() * _ownerEvery;
            for (double now = 0d; now < 8d; now += 0.01d)
            {
                Deliver(_toOwner, now);
                Deliver(_toServer, now);
                if (now >= next && now < 5d)
                {
                    next = now + _ownerEvery * (0.5d + _random.NextDouble());
                    _there.Owners = ++_ownerChanges;
                    _there.Revision++;
                }

                if (now >= edit)
                {
                    edit = double.MaxValue;
                    Edit(now);
                }

                if ((int)(now * 100d + 0.5d) % (int)(Turn * 100d) == 0)
                {
                    Flush(now);
                }
            }

            return (_here.Servers != 1 || _there.Servers != 1, _here.Owners != _ownerChanges ||
                                                               _there.Owners != _ownerChanges);
        }

        private static void Deliver(List<(double At, Action Do)> line, double now)
        {
            while (line.Count > 0 && line[0].At <= now)
            {
                Action action = line[0].Do;
                line.RemoveAt(0);
                action();
            }
        }

        private void Edit(double now)
        {
            _here.Servers = 1;
            _here.Revision++;
            if (_way != Way.Game)
            {
                _held.Note(1, Door, 0, 1, now);
            }

            if (_way == Way.AskOwner)
            {
                Action arrive = () =>
                {
                    _there.Revision += _there.Servers == 1 ? 0u : 1u;
                    _there.Servers = 1;
                };
                _toOwner.Add((now + _delay, arrive));
                _held.Sent(1, Sign(now));
            }
        }

        private long Sign(double now)
        {
            _toOwner.Add((now + _delay, () => _toServer.Add((now + 2d * _delay, () => _signs.Back(1)))));
            return _signs.Sent(1);
        }

        private void Flush(double now)
        {
            if (_there.Revision > _there.OtherHas)
            {
                _there.OtherHas = _there.Revision;
                (uint revision, int owners, int servers) = (_there.Revision, _there.Owners, _there.Servers);
                _toServer.Add((now + _delay, () => ToServer(revision, owners, servers)));
            }

            if (_here.Revision > _here.OtherHas)
            {
                _here.OtherHas = _here.Revision;
                (uint revision, int owners, int servers) = (_here.Revision, _here.Owners, _here.Servers);
                _toOwner.Add((now + _delay, () => ToOwner(revision, owners, servers)));
            }

            if (_held.Holds(1) && _held.Ticket(1) == null && _here.OtherHas >= _here.Revision)
            {
                _held.Sent(1, Sign(now));
            }
            else if (_held.Holds(1) && _held.Ticket(1) is { } ticket && _signs.IsBack(1, ticket))
            {
                Finish();
            }
            else
            {
                // nothing is held, or the answer is still on its way
            }
        }

        private void Finish()
        {
            if (_way == Way.HoldAndPutBack && _held.OnceMore(1))
            {
                _here.Revision++;
            }
            else
            {
                _held.Release(1);
            }
        }

        // the game's own rule on a player's PC
        private void ToOwner(uint revision, int owners, int servers)
        {
            _there.OtherHas = revision;
            if (revision > _there.Revision)
            {
                (_there.Revision, _there.Owners, _there.Servers) = (revision, owners, servers);
            }
        }

        private void ToServer(uint revision, int owners, int servers)
        {
            uint ours = _here.Revision;
            bool held = _held.Holds(1);
            uint limit = held && revision > 0u ? revision - 1u : ours;
            _here.OtherHas = revision;
            if (revision <= limit)
            {
                return;
            }

            (_here.Revision, _here.Owners, _here.Servers) = (revision, owners, servers);
            if (held)
            {
                Settle(revision, ours);
            }
        }

        private void Settle(uint theirs, uint ours)
        {
            bool back = _held.Judge(1, _ => _here.Servers).Count > 0;
            _here.Servers = back ? 1 : _here.Servers;
            uint step = back && _way == Way.HoldAndPutBack ? _held.Step(1) : 0u;
            step = step == 0u && theirs <= ours ? 1u : step;
            _here.Revision = step > 0u ? RevisionRules.Above(theirs, ours, step) : theirs;
        }
    }
}
