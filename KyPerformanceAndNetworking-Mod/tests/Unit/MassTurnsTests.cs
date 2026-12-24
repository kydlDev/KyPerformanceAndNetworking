// MassTurnsTests.cs - unit tests: very many actions in one moment are spread, none is lost, the order stays (EXT-02).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.MassActions.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class MassTurnsTests
{
    private const int AlwaysNow = MassTurns<int, int>.AlwaysNow;
    private const double FrameMs = MassTurns<int, int>.FrameMs;

    [Test]
    public void NormalSwings_NeverWait()
    {
        var turns = new MassTurns<int, int>();
        for (int frame = 0; frame < 100; frame++)
        {
            for (int i = 0; i < AlwaysNow; i++)
            {
                Assert.That(turns.MayNow(frame, i), Is.True);
                turns.Spent(frame, 10d);
            }
        }

        Assert.That(turns.IsMass, Is.False);
    }

    [Test]
    public void ManyCheapOnes_AllNow()
    {
        var turns = new MassTurns<int, int>();
        Assert.That(Enumerable.Range(0, 1000).All(i => turns.MayNow(1, i)), Is.True, "they cost nothing");
    }

    [Test]
    public void OnTheSameThing_TheOrderStays()
    {
        var turns = new MassTurns<string, int>();
        turns.Wait("tree", 1);
        Assert.That(turns.MayNow(1, "tree"), Is.False, "an older one still waits");
        turns.Wait("tree", 2);
        Assert.That(turns.MayNow(1, "rock"), Is.True);
        Assert.That(turns.Next().Action, Is.EqualTo(1));
        Assert.That(turns.MayNow(1, "tree"), Is.False);
        Assert.That(turns.Next().Action, Is.EqualTo(2));
        Assert.That(turns.MayNow(1, "tree"), Is.True);
    }

    // a deposit of 150 parts in one swing, half a millisecond each: 75 ms in one frame without this
    [Test]
    public void ADepositInOneSwing_NoLongFrame_NothingLost()
    {
        const double cost = 0.5d;
        var turns = new MassTurns<int, int>();
        var done = new List<int>();
        double longest = 0d;
        for (int part = 0; part < 150; part++)
        {
            if (turns.MayNow(0, 1))
            {
                done.Add(part);
                longest = turns.Spent(0, cost);
            }
            else
            {
                turns.Wait(1, part);
            }
        }

        int frames = 1;
        while (turns.IsMass)
        {
            double spent = 0d;
            do
            {
                done.Add(turns.Next().Action);
                spent += cost;
            } while (turns.IsMass && spent < FrameMs);

            longest = Math.Max(longest, spent);
            frames++;
        }

        Assert.That(done, Is.EqualTo(Enumerable.Range(0, 150)));
        Assert.That(longest, Is.LessThanOrEqualTo(FrameMs + cost));
        Assert.That(frames, Is.LessThan(25), "less than half a second");
    }

    [Test]
    public void Effects_FewPerFrameAndSecond()
    {
        var effects = new EffectTurns();
        int shown = 0;
        for (int frame = 0; frame < 60; frame++)
        {
            int inFrame = Enumerable.Range(0, 20).Count(_ => effects.MayShow(frame, frame / 60d));
            Assert.That(inFrame, Is.LessThanOrEqualTo(EffectTurns.PerFrame));
            shown += inFrame;
        }

        Assert.That(shown, Is.EqualTo(EffectTurns.PerSecond));
        Assert.That(effects.MayShow(100, 1.01d), Is.True);
    }
}
