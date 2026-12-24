// ForgettingTests.cs - unit tests: what is remembered about a player, a creature or a message is forgotten again.

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;
using KyPerformanceAndNetworking.Features.Memory.Domain;
using KyPerformanceAndNetworking.Features.Motion.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>
///     Somebody who leaves and comes back is a new player, and a world that is opened again knows nothing of the last
///     one. A rest that stays behind shows up hours later, so each of these is tested by itself.
/// </summary>
public class ForgettingTests
{
    [Test]
    public void ZoneSteps_WhoLeft_IsNewAgain_TheOthersAreNot()
    {
        var steps = new ZoneSteps<string>();
        steps.Stepped("Ada", 1, 1);
        steps.Stepped("Bob", 1, 1);
        steps.Left("Ada");
        Assert.That(steps.Stepped("Ada", 2, 1), Is.False, "the first look at her again");
        Assert.That(steps.Stepped("Bob", 2, 1), Is.True);
        steps.Clear();
        Assert.That(steps.Stepped("Bob", 3, 1), Is.False);
    }

    [Test]
    public void Agreement_WhoLeft_CanDoNothing_ClearForgetsOurOwnToo()
    {
        var agreement = new Agreement<string>();
        agreement.OwnIs(new[] { "pack-1" });
        agreement.Heard("Ada", Agreement<string>.Form, new[] { "pack-1" });
        agreement.Heard("Bob", Agreement<string>.Form, new[] { "pack-1" });
        Assert.That(agreement.Known, Is.EquivalentTo(new[] { "Ada", "Bob" }));
        agreement.Left("Ada");
        agreement.Left("nobody");
        Assert.That(agreement.Both("Ada", "pack-1"), Is.False);
        Assert.That(agreement.Both("Bob", "pack-1"), Is.True);

        agreement.Clear();
        Assert.That(agreement.Known, Is.Empty);
        Assert.That(agreement.Own, Is.Empty);
        Assert.That(agreement.OwnIs(new[] { "pack-1" }), Is.True, "the next world has to be told again");
        Assert.That(agreement.Both("Bob", "pack-1"), Is.False);
    }

    [Test]
    public void MessageGuard_WhoComesBack_HasTheWholeShare()
    {
        var guard = new MessageGuard<string>();
        for (int i = 0; i < MessageGuard<string>.PerSecond; i++)
        {
            Assert.That(guard.Allows("Ada", 10, 5d), Is.True);
        }

        Assert.That(guard.Allows("Ada", 10, 5.5d), Is.False);
        guard.Left("Ada");
        Assert.That(guard.Allows("Ada", 10, 5.5d), Is.True);
    }

    [Test]
    public void ClockEase_Clear_OwesNothing()
    {
        var ease = new ClockEase();
        Assert.That(ease.Heard(10.8d, 10d), Is.Zero);
        Assert.That(ease.Step(0.1d), Is.EqualTo(0.04d).Within(1e-9));
        ease.Clear();
        Assert.That(ease.Step(0.1d), Is.Zero);
    }

    [Test]
    public void Echoes_Clear_CountsFromOneAgain()
    {
        var echoes = new Echoes<string>();
        long number = echoes.Sent("Ada");
        echoes.Back("Ada");
        Assert.That(echoes.IsBack("Ada", number), Is.True);
        echoes.Clear();
        Assert.That(echoes.IsBack("Ada", number), Is.False);
        Assert.That(echoes.Sent("Ada"), Is.EqualTo(1L));
    }

    [Test]
    public void OnlyOnce_Clear_TakesTheSameNumberAgain()
    {
        var once = new OnlyOnce();
        Assert.That(once.IsNew(7L, 0d), Is.True);
        Assert.That(once.IsNew(7L, 1d), Is.False);
        once.Clear();
        Assert.That(once.Count, Is.Zero);
        Assert.That(once.IsNew(7L, 2d), Is.True);
        Assert.That(once.IsNew(8L, 3d + OnlyOnce.Seconds), Is.True);
        Assert.That(once.Count, Is.EqualTo(1), "the order was forgotten with the numbers");
    }

    [Test]
    public void OldEntries_Clear_LeavesTheNextListAlone()
    {
        var old = new OldEntries<string>();
        var list = new Dictionary<string, long> { ["wall"] = 1L };
        Assert.That(old.Forget(list, 0d), Is.Zero);
        old.Clear();
        Assert.That(old.Forget(list, 1d), Is.Zero, "it is seen for the first time again");
        Assert.That(old.Forget(list, OldEntries<string>.KeepSeconds), Is.Zero, "less than the time since then");
        Assert.That(old.Forget(list, OldEntries<string>.KeepSeconds + 1d), Is.EqualTo(1));
        Assert.That(list, Is.Empty);
    }

    [Test]
    public void CalmMoves_TidyForgetsOnlyWhatNobodyLooksAt()
    {
        var calm = new CalmMoves<string>();
        calm.Moved("wolf", 1L, 0d);
        calm.Moved("boar", 1L, 0d);
        const double Later = CalmMoves<string>.Together + 1d;
        calm.Moves("boar", 2L, 0d, Later);
        calm.Tidy(Later);

        // back to player 1 needs twice the gain, as long as the move away from him is remembered
        Assert.That(Agrees(calm, "wolf", 1L, CalmMoves<string>.Margin, Later), Is.True, "forgotten");
        Assert.That(Agrees(calm, "boar", 1L, CalmMoves<string>.Margin, Later), Is.False, "remembered");
        Assert.That(Agrees(calm, "boar", 1L, CalmMoves<string>.Margin * 2d, Later), Is.True);
        calm.Clear();
        Assert.That(Agrees(calm, "boar", 1L, CalmMoves<string>.Margin, Later), Is.True);
    }

    private static bool Agrees(CalmMoves<string> calm, string creature, long to, double gain, double now)
    {
        return Enumerable.Range(0, CalmMoves<string>.Looks).Select(_ => calm.Moves(creature, to, gain, now)).Last();
    }

    [Test]
    public void CalmMoves_EveryMoveSoonAfterTheLast_WaitsTwiceAsLong_UpToTheLimit()
    {
        var calm = new CalmMoves<string>();
        double now = 0d;
        foreach (double pause in new[] { 20d, 40d, 80d, CalmMoves<string>.LongestHold, CalmMoves<string>.LongestHold })
        {
            calm.Moved("wolf", 1L, now);
            Assert.That(Agrees(calm, "wolf", 2L, 1000d, now + pause - 0.1d), Is.False, $"{pause} s");
            Assert.That(calm.Moves("wolf", 2L, 1000d, now + pause), Is.True, $"{pause} s");
            now += pause;
        }

        now += CalmMoves<string>.Together;
        calm.Moved("wolf", 1L, now);
        Assert.That(Agrees(calm, "wolf", 2L, 1000d, now + CalmMoves<string>.Hold), Is.True, "calm for long: as new");
    }

    [Test]
    public void Spot_CalculatesAndCompares()
    {
        var one = new Spot(1f, 2f, 2f);
        Assert.That(one.Length, Is.EqualTo(3f));
        Assert.That(one + one, Is.EqualTo(one * 2f));
        Assert.That((one - one).Length, Is.Zero);
        Assert.That(one.Equals((object)new Spot(1f, 2f, 2f)), Is.True);
        Assert.That(one.GetHashCode(), Is.EqualTo(new Spot(1f, 2f, 2f).GetHashCode()));
        Assert.That(one.Equals("a text"), Is.False);
        foreach (Spot other in new[] { new Spot(0f, 2f, 2f), new Spot(1f, 0f, 2f), new Spot(1f, 2f, 0f) })
        {
            Assert.That(one.Equals(other), Is.False);
        }
    }

    [TestCase(0f, 0.2d)]
    [TestCase(29.9f, 0.2d)]
    [TestCase(30f, 0.4d)]
    [TestCase(79.9f, 0.4d)]
    [TestCase(80f, 0.8d)]
    [TestCase(1000f, 0.8d)]
    public void PlayClock_FarFigures_MayBeShownLater(float meters, double limit)
    {
        Assert.That(PlayClock.LimitAt(meters), Is.EqualTo(limit).Within(1e-9));
    }

    [Test]
    public void PlayClock_NeverRunsBackwards_AndKeepsTheLimit()
    {
        var clock = new PlayClock();
        var random = new Random(3);
        double now = 100d, next = now, last = double.NegativeInfinity;
        while (now < 160d)
        {
            now += 0.016d;
            if (now >= next)
            {
                clock.Arrived(now - random.NextDouble() * 0.1d, now, true);
                next = now + 0.05d + random.NextDouble() * 0.05d;
            }

            double shown = clock.Advance(now, 0.016d, PlayClock.NearLimit);
            Assert.That(shown, Is.GreaterThan(last));
            Assert.That(clock.Delay, Is.InRange(0.05d, PlayClock.NearLimit));
            last = shown;
        }

        Assert.That(now - last, Is.InRange(0.05d, PlayClock.NearLimit + 0.05d));
    }
}
