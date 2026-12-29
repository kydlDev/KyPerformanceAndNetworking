// HuntMemoryTests.cs - unit tests: whom a creature hunts, told by its owner or seen by a blow (OWN-01).

using KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HuntMemoryTests
{
    private const int Troll = 7;
    private const long Archer = 1L;
    private const long Victim = 2L;
    private const long Third = 3L;

    [Test]
    public void ABlow_NamesTheHuntedPlayer_WhenTheOwnerSaysNothing()
    {
        var memory = new HuntMemory<int>();
        Assert.That(memory.Struck(Troll, Victim, Archer, 100d), Is.True);
        Assert.That(memory.Of(Troll, Archer, 109d), Is.EqualTo(Victim));
        Assert.That(memory.Of(Troll, Archer, 110d), Is.EqualTo(HuntedFirst.Nobody), "too old");
    }

    [Test]
    public void TheLastBlow_Counts()
    {
        var memory = new HuntMemory<int>();
        memory.Struck(Troll, Victim, Archer, 100d);
        memory.Struck(Troll, Third, Archer, 101d);
        Assert.That(memory.Of(Troll, Archer, 102d), Is.EqualTo(Third));
    }

    [Test]
    public void WhatTheOwnerSays_IsBetterThanABlow_WhileItIsFresh()
    {
        var memory = new HuntMemory<int>();
        memory.Told(Troll, Victim, Archer, 100d);
        Assert.That(memory.Struck(Troll, Third, Archer, 104d), Is.False);
        Assert.That(memory.Of(Troll, Archer, 104d), Is.EqualTo(Victim));
        Assert.That(memory.Struck(Troll, Third, Archer, 105d), Is.True);
        Assert.That(memory.Of(Troll, Archer, 105d), Is.EqualTo(Third));
    }

    [Test]
    public void AfterItChangedHands_TheOldNews_DoNotCount()
    {
        var memory = new HuntMemory<int>();
        memory.Told(Troll, Victim, Archer, 100d);
        Assert.That(memory.Of(Troll, Victim, 101d), Is.EqualTo(HuntedFirst.Nobody));
        Assert.That(memory.Struck(Troll, Archer, Victim, 101d), Is.True, "the new owner has said nothing yet");
        Assert.That(memory.Of(Troll, Victim, 102d), Is.EqualTo(Archer));
    }

    [Test]
    public void Tidy_ForgetsOnlyWhatIsOld()
    {
        var memory = new HuntMemory<int>();
        memory.Told(Troll, Victim, Archer, 100d);
        memory.Struck(8, Victim, Archer, 100d);
        Assert.That(memory.Tidy(106d), Is.EqualTo(1));
        Assert.That(memory.Count, Is.EqualTo(1));
        memory.Clear();
        Assert.That(memory.Count, Is.Zero);
    }
}
