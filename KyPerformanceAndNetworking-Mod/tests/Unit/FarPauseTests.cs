// FarPauseTests.cs - unit tests: which changes wait, and never longer than 0.4 seconds (NET-25).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FarPauseTests
{
    [TestCase(81f, true, true, false, true, TestName = "AFarWallHeKnows_Waits")]
    [TestCase(80f, true, true, false, false, TestName = "ANearWall_GoesAtOnce")]
    [TestCase(200f, false, true, false, false, TestName = "AFarCreature_GoesAtOnce")]
    [TestCase(200f, true, false, false, false, TestName = "ANewWall_OrANewOwner_GoesAtOnce")]
    [TestCase(200f, true, true, true, false, TestName = "WhatIsAskedFor_GoesAtOnce")]
    public void Waits_Cases(float metres, bool still, bool known, bool forced, bool expected)
    {
        Assert.That(FarPause.Waits(metres, still, known, forced), Is.EqualTo(expected));
    }

    [Test]
    public void ItOpens_EveryFourTenths_ForAllPacketsOfThatTurn_AndForEveryPlayerByHimself()
    {
        var pause = new FarPause();
        Assert.That(pause.IsOpen(1L, 10d), Is.True, "the first look");
        Assert.That(pause.IsOpen(1L, 10.03d), Is.True, "another packet of the same turn");
        Assert.That(pause.IsOpen(1L, 10.05d), Is.False);
        Assert.That(pause.IsOpen(2L, 10.05d), Is.True, "another player");
        Assert.That(pause.IsOpen(1L, 10.39d), Is.False);
        Assert.That(pause.IsOpen(1L, 10.41d), Is.True);
        pause.Clear();
        Assert.That(pause.IsOpen(1L, 10.42d), Is.True, "a new world");
    }
}
