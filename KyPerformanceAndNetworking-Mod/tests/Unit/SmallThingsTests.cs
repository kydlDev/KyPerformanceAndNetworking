// SmallThingsTests.cs - unit tests: turns of watched folders, room for grass (C09).

using System;
using System.Linq;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: turns of watched folders, room for grass (C09).</summary>
[TestFixture]
internal sealed class SmallThingsTests
{
    [Test]
    public void EveryFolder_IsLookedAt_OnceInFiveSeconds()
    {
        var turns = new WatchTurns();
        object[] folders = Enumerable.Range(0, 50).Select(_ => new object()).ToArray();
        int[] looks = new int[folders.Length];
        int most = 0;
        for (double now = 0d; now < 60d; now += 0.75d)
        {
            int before = looks.Sum();
            for (int i = 0; i < folders.Length; i++)
            {
                looks[i] += turns.IsDue(folders[i], now) ? 1 : 0;
            }

            most = Math.Max(most, looks.Sum() - before);
        }

        Assert.That(looks, Is.All.InRange(9, 12));
        Assert.That(most, Is.LessThan(folders.Length / 2), "not all in the same moment");
    }

    [TestCase(64, 65, 128)]
    [TestCase(64, 64, 64)]
    [TestCase(128, 1023, 1024)]
    [TestCase(1024, 2000, 2000)]
    [TestCase(0, 1, 64)]
    public void Room_Doubles_UpToWhatIsNeeded(int now, int wanted, int expected)
    {
        Assert.That(GrassRoom.For(now, wanted), Is.EqualTo(expected));
    }
}
