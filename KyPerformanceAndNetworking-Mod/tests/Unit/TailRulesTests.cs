// TailRulesTests.cs - unit tests: a tail is at the same place after the same time, at any frame rate (FIX-26).

using System;
using KyPerformanceAndNetworking.Features.Fixes.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class TailRulesTests
{
    private static double LeftAfterASecond(float perFrame, int frames)
    {
        double left = 1d;
        for (int i = 0; i < frames; i++)
        {
            left *= 1d - TailRules.PartOfWay(perFrame, 1f / frames);
        }

        return left;
    }

    [TestCase(15)]
    [TestCase(30)]
    [TestCase(144)]
    public void PartOfWay_TheSamePlaceAfterASecond(int frames)
    {
        Assert.That(LeftAfterASecond(0.1f, frames), Is.EqualTo(LeftAfterASecond(0.1f, 60)).Within(1e-4));
    }

    [Test]
    public void PartOfWay_AtSixtyFramesItIsTheGamesOwn()
    {
        Assert.That(TailRules.PartOfWay(0.1f, 1f / 60f), Is.EqualTo(0.1f).Within(1e-5));
        Assert.That(TailRules.PartOfWay(1f, 0.02f), Is.EqualTo(1f));
        Assert.That(TailRules.PartOfWay(0f, 0.02f), Is.Zero);
    }

    [Test]
    public void PartOfWay_AFreezeCountsAsATenthOfASecond()
    {
        Assert.That(TailRules.PartOfWay(0.1f, 3f), Is.EqualTo(1f - (float)Math.Pow(0.9d, 6d)).Within(1e-5));
    }
}
