// NetworkEdgeTests.cs - unit tests: what is sent between the PCs, exactly at the limits of its rules.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class NetworkEdgeTests
{
    private static readonly (byte, int) Health = (1, 10);
    private static readonly (byte, int) Fuel = (1, 11);

    [Test]
    public void AwakeInsides_AfterClear_TheSameZonesWakeAgain()
    {
        var awake = new AwakeInsides();
        Assert.That(awake.Players(new[] { (0, 0) }).Count, Is.EqualTo(9));
        Assert.That(awake.Players(new[] { (0, 0) }), Is.Empty);
        awake.Clear();
        Assert.That(awake.Players(new[] { (0, 0) }).Count, Is.EqualTo(9));
    }

    [Test]
    public void ClockEase_ALongStep()
    {
        var clock = new ClockEase();
        Assert.That(clock.Heard(0.5d, 0d), Is.Zero);
        Assert.That(clock.Step(2d), Is.EqualTo(0.5d));
    }

    [Test]
    public void EncodedRecords_KeepsForTwoPeriods()
    {
        var records = new EncodedRecords<string>();
        byte[] first = { 1 };
        records.Keep("a", 1u, first, 0d);
        records.Keep("b", 1u, new byte[] { 2 }, EncodedRecords<string>.Period);
        Assert.That(records.Count, Is.EqualTo(2));
        Assert.That(records.TryGet("a", 2u, 2.5d, out byte[] other), Is.False);
        Assert.That(other, Is.Null);
        Assert.That(records.TryGet("unknown", 0u, 2.5d, out _), Is.False);
        Assert.That(records.TryGet("a", 1u, 2d * EncodedRecords<string>.Period, out _), Is.False);
        Assert.That(records.TryGet("b", 1u, 2d * EncodedRecords<string>.Period, out _), Is.True);
        records.Keep("c", 1u, first, 4.5d);
        records.Clear();
        Assert.That(records.Count, Is.Zero);
    }

    [Test]
    public void FastStates_OfANewOwner_BeginAgain()
    {
        var states = new FastStates<string, int>();
        Assert.That(states.Take("boat", (1, 5u), (1, 1u), 10, 10d), Is.True);
        Assert.That(states.Take("boat", (2, 3u), (2, 1u), 20, 10d), Is.True);
        long order = states.All.Single().Value.Order;
        Assert.That(states.Take("boat", (2, 4u), (2, 1u), 30, 10d), Is.True);
        Assert.That(states.All.Single().Value.Order, Is.GreaterThan(order));
        states.Clean(10d + FastStates<string, int>.KeptSeconds);
        Assert.That(states.All.Count(), Is.EqualTo(1));
        states.Clear();
        Assert.That(states.All, Is.Empty);
    }

    [Test]
    public void HeldEdits_ChangedBack_IsNotOldAnyMore()
    {
        var edits = new HeldEdits<string>();
        edits.Note("chest", Health, 1, 2, 0d);
        edits.Note("chest", Health, 2, 1, 0d);
        Assert.That(edits.Judge("chest", _ => 1), Is.Empty);
        Assert.That(edits.Count, Is.Zero);
    }

    [Test]
    public void HeldEdits_WhatTheOwnerChangedHimself_StaysHis()
    {
        var edits = new HeldEdits<string>();
        edits.Note("chest", Health, 1, 2, 0d);
        edits.Note("chest", Fuel, 1, 2, 0d);
        Assert.That(edits.Step("chest"), Is.EqualTo(1u));
        IReadOnlyList<((byte Kind, int Hash) Field, object Value)> back =
            edits.Judge("chest", field => field == Health ? 1 : 77);
        Assert.That(back.Single().Field, Is.EqualTo(Health));
        Assert.That(edits.Of("chest").Single().Field, Is.EqualTo(Health));
        Assert.That(edits.Step("chest"), Is.EqualTo(2u));
    }

    [Test]
    public void HeldEdits_SentOnceMore_AndForgotten()
    {
        var edits = new HeldEdits<string>();
        edits.Note("chest", Health, 1, 2, 0d);
        edits.Sent("chest", 5L);
        Assert.That(edits.Ticket("chest"), Is.EqualTo(5L));
        Assert.That(edits.OnceMore("chest"), Is.True);
        Assert.That(edits.OnceMore("chest"), Is.False);
        Assert.That(edits.Expire(HeldEdits<string>.Seconds), Is.Zero);
        edits.Clear();
        Assert.That(edits.Count, Is.Zero);
    }

    [Test]
    public void WaitsAndLines_AtTheirLimits()
    {
        Assert.That(new LeaveWait().GoesOn(10, LeaveWait.Longest), Is.False);
        var line = new LineEstimate();
        line.Read(0d, 50, 0.9f, 0d);
        Assert.That(line.Trouble, Is.False);
        line.Read(1d, 50, 1f, 50d);
        Assert.That(line.Trouble, Is.False);
        Assert.That(new MessageGuard<int>().Allows(1, MessageGuard<int>.Largest, 0d), Is.True);
        Assert.That(PickRules.ChangesHands(PickRules.Near, 99f), Is.False);
        Assert.That(PickRules.ChangesHands(0f, PickRules.Away), Is.False);
    }

    [Test]
    public void MarkerSlide_NorthToo()
    {
        var slide = new MarkerSlide();
        slide.Heard(0f, 100f, 0d);
        slide.Heard(0f, 110f, 1d);
        Assert.That(slide.At(1d).North, Is.EqualTo(100f));
        Assert.That(slide.At(1.65d).North, Is.EqualTo(105f).Within(0.001f));
    }

    [Test]
    public void OneByOne_BeginsAnew_AndGrows()
    {
        var turns = new OneByOne<int>();
        turns.Begin(new[] { 1, 2 });
        turns.Begin(Enumerable.Range(0, 10));
        Assert.That(turns.Waiting, Is.EqualTo(10));
        turns.Add(10);
        Assert.That(turns.Share(0.5d), Is.EqualTo(6));
        turns.Begin(Enumerable.Range(0, 10));
        turns.Take();
        turns.Take();
        turns.Add(10);
        Assert.That(turns.Share(1d), Is.EqualTo(9));
        Assert.That(turns.Share(0.5d), Is.EqualTo(5));
    }

    [Test]
    public void OnlyOnce_AtItsLimit()
    {
        var once = new OnlyOnce();
        Assert.That(once.IsNew(1L, 40d), Is.True);
        Assert.That(once.IsNew(1L, 50d), Is.False);
        Assert.That(once.IsNew(1L, 40d + OnlyOnce.Seconds), Is.False);
        once.Clear();
        Assert.That(once.IsNew(1L, 100d), Is.True);
        Assert.That(once.IsNew(2L, 101d), Is.True);
        Assert.That(once.IsNew(1L, 102d), Is.False);
    }

    [Test]
    public void Packing_Check_IsTheKnownSum()
    {
        Assert.That(Packing.Check(Encoding.ASCII.GetBytes("Wikipedia")), Is.EqualTo(0x11E60398u));
    }

    [Test]
    public void Packing_TheLargestMessage_GoesThroughWhole()
    {
        byte[] data = Mixed(Packing.Most, 64);
        byte[] packed = Packing.Pack(data);
        Assert.That(packed, Is.Not.Null);
        Assert.That(Packing.TryUnpack(packed, data.Length, Packing.Check(data), out byte[] same), Is.True);
        Assert.That(same, Is.EqualTo(data));
        Assert.That(Packing.Pack(new byte[Packing.Most + 1]), Is.Null);
    }

    [Test]
    public void Packing_AWrongSize_IsRefused()
    {
        byte[] data = Mixed(4000, 8);
        byte[] packed = Packing.Pack(data);
        byte[] half = data.Take(2000).ToArray();
        Assert.That(Packing.TryUnpack(packed, half.Length, Packing.Check(half), out byte[] refused), Is.False);
        Assert.That(refused, Is.Null);
    }

    [Test]
    public void PathAhead_ByHand()
    {
        var path = new PathAhead();
        path.See(0f, 0f, 0d);
        Assert.That(path.See(32f, 16f, 2d), Is.EqualTo((24f, 12f)));
        var slow = new PathAhead();
        slow.See(0f, 0f, 0d);
        Assert.That(slow.See(8f, 0f, 1d), Is.EqualTo((12f, 0f)));
        var fast = new PathAhead();
        fast.See(0f, 0f, 0d);
        Assert.That(fast.See(60f, 0f, 1d).X, Is.EqualTo(64f).Within(0.001f));
    }

    [Test]
    public void Quiet_AtItsLimits()
    {
        Assert.That(QuietRules.TellsLoose(0d, 0.5f, 0f), Is.True);
        Assert.That(QuietRules.TellsLoose(0d, 0f, 1.5f), Is.True);
        Assert.That(QuietRules.TellsCreature(false, 0f, 0f, QuietRules.StillSpeed, 0f), Is.True);
        Assert.That(QuietRules.TellsCreature(false, 0f, 0f, 0f, QuietRules.StillSpeed), Is.True);
        Assert.That(QuietRules.TellsCreature(false, 0.03f, 0f, 0f, 0f), Is.True);
        Assert.That(QuietRules.TellsCreature(false, 0f, 1.5f, 0f, 0f), Is.True);
        Assert.That(QuietRules.TellsSpeed(1f, QuietRules.StillSpeed, 0f), Is.True);
        Assert.That(QuietRules.TellsSpeed(QuietRules.StillSpeed, 0f, 1f), Is.False);
    }

    [Test]
    public void SmallNumbers_AQuarterTurn()
    {
        Assert.That(SmallNumbers.Angle(16384), Is.EqualTo(90f));
        Assert.That(SmallNumbers.Angle(90f), Is.EqualTo((ushort)16384));
        Assert.That(SmallNumbers.Angle(-90f), Is.EqualTo((ushort)49152));
    }

    [Test]
    public void Upload_ByHand()
    {
        var share = new UploadShare();
        Assert.That(share.Look(0d, 1000000d, 1, 1, 10d), Is.EqualTo(1000000d));
        Assert.That(share.Look(1d, 1000000d, 4, 2, 500000d), Is.EqualTo(450000d).Within(0.01d));
        Assert.That(share.Look(2d, 1000000d, 4, 2, 0d), Is.EqualTo(405000d).Within(0.01d));
        Assert.That(share.Look(6d, 1000000d, 4, 0, 0d), Is.EqualTo(405000d).Within(0.01d));
        Assert.That(share.Look(7d, 1000000d, 4, 0, 0d), Is.EqualTo(425250d).Within(0.01d));
        share.Clear();
        Assert.That(share.Total, Is.Zero);
    }

    /// Zeros with now and then a number of its own.
    private static byte[] Mixed(int size, int every)
    {
        var random = new Random(1);
        byte[] data = new byte[size];
        for (int i = 0; i < size; i += every)
        {
            data[i] = (byte)random.Next(256);
        }

        return data;
    }
}
