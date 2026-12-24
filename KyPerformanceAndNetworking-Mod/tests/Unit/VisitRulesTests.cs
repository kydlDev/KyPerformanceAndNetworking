// VisitRulesTests.cs - unit tests: stations rest without losing time (SIM-17), sounds pause without flutter (SIM-20).

using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Stations.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class VisitRulesTests
{
    [TestCase(5d, true, false, true)]
    [TestCase(31d, true, false, false)]
    [TestCase(1d, false, false, false)]
    [TestCase(5d, false, true, true)]
    [TestCase(11d, false, true, false)]
    [TestCase(20d, true, true, true)]
    [TestCase(-3d, true, true, false)]
    public void Rests_OnlyWhatCanWait(double since, bool idle, bool far, bool rests)
    {
        Assert.That(VisitRules.Rests(since, idle, far), Is.EqualTo(rests));
    }

    // the game's loop over an hour, visited every ten seconds, with and without the visits that are left out
    [Test]
    public void MayWait_TheSameHoneyAtTheSameVisit()
    {
        (int game, int ours, int written) = (0, 0, 0);
        double gameProduct = 0d;
        double product = 0d;
        double last = 0d;
        for (double now = 10d; now <= 3600d * 4d; now += 10d)
        {
            gameProduct += 10d;
            if (gameProduct > 1200d)
            {
                game++;
                gameProduct = 0d;
            }

            if (!VisitRules.MayWait(now - last, product, 1200d))
            {
                product += now - last;
                last = now;
                written++;
                if (product > 1200d)
                {
                    ours++;
                    product = 0d;
                }
            }

            Assert.That(ours, Is.EqualTo(game), $"after {now}s");
        }

        Assert.That(written, Is.LessThan(3600 * 4 / 10 / 5));
    }

    [Test]
    public void Pauses_NoFlutterAtTheEdge()
    {
        Assert.That(HearingRules.Pauses(20f, 20f, false), Is.False);
        Assert.That(HearingRules.Pauses(24f, 20f, false), Is.True);
        Assert.That(HearingRules.Pauses(22f, 20f, true), Is.True);
        Assert.That(HearingRules.Pauses(20.5f, 20f, true), Is.False);
    }
}
