// OneByOneTests.cs - unit tests: everybody gets one turn per round, and a round never takes longer than it may
// (OWN-02).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class OneByOneTests
{
    [TestCase(1, 60d)]
    [TestCase(11, 60d)]
    [TestCase(65, 10d)]
    [TestCase(65, 2d)]
    public void Round_EverybodyOnce_InOrder_WithinItsTime(int players, double fps)
    {
        var round = new OneByOne<int>();
        round.Begin(Enumerable.Range(0, players));
        var served = new List<int>();
        int frames = 0;
        while (round.Waiting > 0)
        {
            frames++;
            int share = round.Share(1d / fps);
            for (int i = 0; i < share; i++)
            {
                served.Add(round.Take());
            }
        }

        Assert.That(served, Is.EqualTo(Enumerable.Range(0, players)));
        Assert.That(frames / fps, Is.LessThanOrEqualTo(OneByOne<int>.RoundSeconds + 1e-9));
    }

    [Test]
    public void FewPlayers_OnePerFrame()
    {
        var round = new OneByOne<int>();
        round.Begin(new[] { 1, 2, 3 });
        Assert.That(round.Share(1d / 60d), Is.EqualTo(1));
        round.Clear();
        Assert.That(round.Waiting, Is.Zero);
        Assert.That(round.Share(1d / 60d), Is.Zero);
    }
}
