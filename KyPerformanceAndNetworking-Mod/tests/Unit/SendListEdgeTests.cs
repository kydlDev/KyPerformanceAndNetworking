// SendListEdgeTests.cs - unit tests: the send list of a player and the short list of a large city, step by step
// (NET-06, NET-28).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SendListEdgeTests
{
    private const int Many = ShortList<Item>.Many;
    private const int Low = 2 * ShortList<Item>.PerPacket;

    [Test]
    public void ShortList_BeforeItBegins_TakesNothing()
    {
        ShortList<Item> list = NewList();
        Assert.That(list.Serves, Is.False);
        list.Add(new Item());
        Assert.That(Taken(list), Is.Empty);
    }

    [Test]
    public void ShortList_Renew_ReplacesTheOldOne()
    {
        ShortList<Item> list = NewList();
        var view = new View(3);
        list.Renew(view.Items, view, false);
        list.Renew(view.Items, view, false);
        Assert.That(Taken(list), Is.EqualTo(view.Items));
        Assert.That(Taken(list, _ => false), Is.Empty);
        Assert.That(list.Serves, Is.True);
        list.Add(view.Items[2]);
        list.End();
        Assert.That(Taken(list), Is.Empty);
    }

    [Test]
    public void ShortList_AChangedOne_GoesOnce_AndOnlyWhenItIsOwed()
    {
        ShortList<Item> list = NewList();
        var view = new View(500);
        list.Renew(view.Items, view, false);
        list.Add(view.Items[1]);
        List<Item> all = Taken(list);
        Assert.That(all, Has.Count.EqualTo(ShortList<Item>.PerPacket + 1));
        Assert.That(all, Is.Unique);
        Assert.That(Taken(list, item => item != view.Items[1]), Does.Not.Contain(view.Items[1]));
    }

    [Test]
    public void ShortList_EndsAfterItsPackets_OrWithTooManyChanges()
    {
        ShortList<Item> list = NewList();
        var view = new View(3);
        list.Renew(view.Items, view, false);
        for (int i = 0; i < ShortList<Item>.Packets; i++)
        {
            Assert.That(list.Serves, Is.True);
            Taken(list);
        }

        Assert.That(list.Serves, Is.False);
        list.Renew(view.Items, view, false);
        for (int i = 0; i < Many; i++)
        {
            Assert.That(list.Serves, Is.True);
            list.Add(new Item());
        }

        Assert.That(list.Serves, Is.False);
    }

    [TestCase(ShortList<Item>.PerKind, true, false, false)]
    [TestCase(ShortList<Item>.PerKind - 1, true, false, true)]
    [TestCase(ShortList<Item>.PerKind - 1, true, true, false)]
    [TestCase(ShortList<Item>.PerKind - 1, false, true, true)]
    public void ShortList_ServesToTheEnd_OnlyWhenItHasAll(int count, bool ofTheWorld, bool farther, bool serves)
    {
        ShortList<Item> list = NewList();
        var view = new View(count);
        view.Items.ForEach(item => item.Kind = ofTheWorld ? SendClass.World : SendClass.Scenery);
        list.Renew(view.Items, view, farther);
        Taken(list, item => item.Number >= count - Low);
        Assert.That(list.Serves, Is.True, "just enough is left");
        Taken(list, item => item.Number > count - Low);
        Assert.That(list.Serves, Is.EqualTo(serves));
    }

    [Test]
    public void Owed_ZonesComeAndGo()
    {
        var logs = new ZoneLogs<Item>();
        var owed = new OwedRecords<Item>(logs);
        var view = new View(2);
        view.Items[1].Zone = 2u;
        Assert.That(owed.MayShorten, Is.True);
        Assert.That(owed.Check(view, 5), Is.Zero);
        owed.Surround(new Dictionary<uint, bool> { [1u] = true, [2u] = true });
        Assert.That(owed.Check(view, 1), Is.EqualTo(1));
        Assert.That(owed.Check(view, 1), Is.EqualTo(1));
        owed.Surround(new Dictionary<uint, bool> { [1u] = true });
        Assert.That(logs.Watched, Is.EqualTo(1));
    }

    [Test]
    public void Owed_Leave_ForgetsEverything()
    {
        City city = NewCity(5);
        Assert.That(city.Owed.Waiting, Is.EqualTo(6));
        city.Owed.Leave();
        Assert.That(city.Owed.Waiting, Is.Zero);
        Assert.That(city.Owed.Zones, Is.Zero);
        city.View.Items.Add(new Item { Zone = 1u });
        Assert.That(city.Owed.Check(city.View, 5), Is.Zero);
    }

    [TestCase(Many, false)]
    [TestCase(Many + 1, true)]
    public void Owed_OnlyALargeCity_HasAShortList(int size, bool isShort)
    {
        City city = NewCity(size);
        Assert.That(city.Owed.IsShort, Is.EqualTo(isShort));
        Assert.That(city.Collect().Far, Is.EqualTo(new[] { city.Far }));
    }

    [Test]
    public void Owed_InACity_WhatIsNewGoesAtOnce_AndIsRemembered()
    {
        City city = NewCity(Many + 1);
        var near = new Item { Number = -5, Zone = 1u };
        var far = new Item { Number = -4, Zone = 2u, IsFar = true };
        city.Appears(near);
        city.Appears(far);
        (List<Item> nearOnes, List<Item> farOnes) = city.Collect();
        Assert.That(nearOnes, Does.Contain(near));
        Assert.That(farOnes, Is.EquivalentTo(new[] { city.Far, far }));

        // the short list is made again, from what is known by place
        city.Surround();
        Assert.That(city.Owed.IsShort, Is.False);
        Assert.That(city.Collect().Near, Does.Contain(near));
    }

    [Test]
    public void Owed_InACity_WithoutTheShortList_NothingSentGoesAgain()
    {
        City city = NewCity(Many + 100);
        city.View.Items.Take(5).ToList().ForEach(item => item.Sent = true);
        city.Owed.MayShorten = false;
        Assert.That(city.Collect().Near, Has.Count.EqualTo(Many + 95));
        city.Owed.MayShorten = true;
        List<Item> near = city.Collect().Near;
        Assert.That(near, Is.Unique);
        Assert.That(city.Owed.IsShort, Is.True);
    }

    [Test]
    public void Owed_ACityThatIsNearlySent_IsNoCityAnyMore()
    {
        City city = NewCity(Many + 1);
        city.View.Items[0].Sent = true;
        city.Surround();
        city.Collect();
        Assert.That(city.Owed.IsShort, Is.True);
        city.Surround();
        Assert.That(city.Collect().Near, Has.Count.EqualTo(Many));
        Assert.That(city.Owed.IsShort, Is.False);
    }

    private static ShortList<Item> NewList()
    {
        return new ShortList<Item>(EqualityComparer<Item>.Default);
    }

    private static List<Item> Taken(ShortList<Item> list, Func<Item, bool> owed = null)
    {
        var into = new List<Item>();
        list.Take(owed ?? (_ => true), into);
        return into;
    }

    private static City NewCity(int size)
    {
        var city = new City(size);
        city.Surround();
        city.Collect();
        return city;
    }

    internal sealed class Item
    {
        internal int Number { get; set; }

        internal uint Zone { get; set; } = 1u;

        internal bool IsFar { get; set; }

        internal bool Sent { get; set; }

        internal SendClass Kind { get; set; } = SendClass.World;
    }

    /// The near things in zone 1, one far thing in zone 2.
    private sealed class City
    {
        private readonly ZoneLogs<Item> _logs = new();

        internal City(int size)
        {
            View = new View(size);
            View.Items.Add(Far);
            Owed = new OwedRecords<Item>(_logs);
        }

        internal Item Far { get; } = new() { Number = 1, Zone = 2u, IsFar = true };

        internal View View { get; }

        internal OwedRecords<Item> Owed { get; }

        internal void Surround()
        {
            Owed.Surround(new Dictionary<uint, bool> { [1u] = true, [2u] = false });
        }

        internal void Appears(Item item)
        {
            View.Items.Add(item);
            _logs.Note(item.Zone, item);
        }

        internal (List<Item> Near, List<Item> Far) Collect()
        {
            var near = new List<Item>();
            var far = new List<Item>();
            Owed.Collect(View, near, far);
            return (near, far);
        }
    }

    private sealed class View : IRecordView<Item>
    {
        internal View(int count)
        {
            Items = Enumerable.Range(0, count).Select(i => new Item { Number = i }).ToList();
        }

        internal List<Item> Items { get; }

        public bool Owes(Item record)
        {
            return !record.Sent;
        }

        public uint ZoneOf(Item record)
        {
            return record.Zone;
        }

        public bool IsSeenFromFar(Item record)
        {
            return record.IsFar;
        }

        public (SendClass Kind, float Value) Rank(Item record)
        {
            return (record.Kind, record.Number);
        }

        public (int East, int North) CellOf(Item record)
        {
            return (record.Number / 100, 0);
        }

        public int Ring((int East, int North) cell)
        {
            return Math.Abs(cell.East);
        }

        public bool GoesFirst(Item record)
        {
            return false;
        }

        public void Walk(uint zone, List<Item> all)
        {
            all.AddRange(Items.Where(item => item.Zone == zone));
        }
    }
}
