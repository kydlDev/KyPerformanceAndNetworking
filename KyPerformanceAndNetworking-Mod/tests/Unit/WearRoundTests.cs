// WearRoundTests.cs - unit tests: every building piece is checked once a second, evenly spread (SIM-02).

using System;
using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WearRoundTests
{
    [TestCase(1000, 60d)]
    [TestCase(10000, 30d)]
    [TestCase(20000, 60d)]
    [TestCase(20000, 144d)]
    public void Round_TakesASecondAtAnySizeAndFrameRate(int pieces, double fps)
    {
        var round = new WearRound();
        int most = 0;
        for (int frame = 1; frame <= fps * 5; frame++)
        {
            int share = round.Share(pieces, 1d / fps);
            most = Math.Max(most, share);
            for (int i = 0; i < share; i++)
            {
                round.Advance(pieces, frame / fps);
            }
        }

        // the game itself needs 3.3 s for 10,000 pieces at 30 frames a second
        Assert.That(round.LastRoundSeconds, Is.EqualTo(1d).Within(0.05d));
        Assert.That(most, Is.LessThanOrEqualTo(pieces / fps + 1d));
    }

    [Test]
    public void Share_AfterALongFrame_IsAtMostOneRound()
    {
        Assert.That(new WearRound().Share(100, 30d), Is.EqualTo(100));
    }

    [Test]
    public void Share_SmallBase_WaitsUntilAPieceIsDue()
    {
        var round = new WearRound();
        Assert.That(round.Share(3, 0.1d), Is.Zero);
        Assert.That(round.Share(3, 0.3d), Is.EqualTo(1));
    }

    [Test]
    public void Advance_EndsTheRoundAtTheLastPiece()
    {
        var round = new WearRound();
        Assert.That(round.Advance(2, 1d), Is.False);
        Assert.That(round.Index, Is.EqualTo(1));
        Assert.That(round.Advance(2, 1.5d), Is.True);
        Assert.That(round.Index, Is.Zero);
        Assert.That(round.LastRoundSeconds, Is.EqualTo(WearRound.RoundSeconds));
        round.Advance(2, 2d);
        round.Advance(2, 4d);
        Assert.That(round.LastRoundSeconds, Is.EqualTo(2.5d));
        round.Clear();
        Assert.That(round.LastRoundSeconds, Is.EqualTo(WearRound.RoundSeconds));
    }

    [Test]
    public void IsLate_OnlyAfterTheRoundsOwnSecond()
    {
        var round = new WearRound();
        Assert.That(round.IsLate(100d), Is.False);
        round.Advance(1, 10d);
        Assert.That(round.IsLate(11d), Is.False);
        Assert.That(round.IsLate(11.1d), Is.True);
    }

    [Test]
    public void Advance_PiecesWereRemoved_StartsAgain()
    {
        var round = new WearRound();
        round.Advance(100, 0d);
        round.Advance(100, 0d);
        Assert.That(round.Advance(1, 0d), Is.True);
        Assert.That(round.Index, Is.Zero);
    }

    [TestCase(9, 50d, true)]
    [TestCase(10, 1.9d, true)]
    [TestCase(10, 2d, false)]
    public void MayGoOn_StopsWhenTheTimeIsUsedUp(int done, double spent, bool expected)
    {
        Assert.That(WearRound.MayGoOn(done, spent, WearRound.FrameBudgetMs), Is.EqualTo(expected));
    }
}
