// CrowdRulesTests.cs - unit tests: nearest few, ground below figures, easy guesses, simpler models (CRW-06, 08, MOT-05,
// NET-35, REN-33).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Motion.Domain;
using KyPerformanceAndNetworking.Features.Remains.Domain;
using Spot = KyPerformanceAndNetworking.Features.Motion.Domain.Spot;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: nearest few, ground below figures, easy guesses, simpler models.</summary>
[TestFixture]
internal sealed class CrowdRulesTests
{
    [Test]
    public void OnlyTheNearestFew_WithinReach()
    {
        (int, float)[] all = Enumerable.Range(1, 30).Select(i => (i, 31f - i)).ToArray();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CrowdLimits.Of(all, 3, 100f), Is.EquivalentTo(new[] { 28, 29, 30 }));
            Assert.That(CrowdLimits.Of(all, 30, 2f), Is.EquivalentTo(new[] { 29, 30 }));
        }
    }

    [Test]
    public void AFigure_FollowsTheGround_OnlyWhenItStoodOnItTwice()
    {
        var ground = new GroundOffset();
        Assert.That(ground.Follows, Is.False);
        ground.Known(10.1f, 10f);
        Assert.That(ground.Follows, Is.False, "one place is not enough");
        ground.Known(12.1f, 12f);
        Assert.That(ground.Follows, Is.True);
        Assert.That(ground.Height(20f), Is.EqualTo(20.1f).Within(0.001f));
        ground.Known(15f, 12f);
        Assert.That(ground.Follows, Is.False, "it jumps, or stands on a floor");
    }

    [TestCase(0.05d, 5.25f, false)]
    [TestCase(0.05d, 5f, true)]
    [TestCase(0.2d, 6f, false)]
    [TestCase(0.25d, 6.25f, true)]
    public void APlace_IsNews_WhenOthersWouldGuessItWrong(double seconds, float x, bool expected)
    {
        Assert.That(GuessRule.IsNews(new Spot(5f, 0f, 0f), new Spot(5f, 0f, 0f), seconds, new Spot(x, 0f, 0f)),
            Is.EqualTo(expected));
    }

    [Test]
    public void ASimplerModel_HasFewerTriangles_AndNoneWithoutASurface()
    {
        const int side = 20;
        var points = new List<float>();
        var corners = new List<int>();
        for (int i = 0; i <= side; i++)
        {
            for (int j = 0; j <= side; j++)
            {
                points.AddRange(new[] { i, 0f, j });
                if (i < side && j < side)
                {
                    int a = i * (side + 1) + j;
                    corners.AddRange(new[] { a, a + 1, a + side + 1, a + 1, a + side + 2, a + side + 1 });
                }
            }
        }

        int[] simpler = SimplerModel.Of(points.ToArray(), Array.Empty<float>(), corners.ToArray(), 4f);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(simpler, Has.Length.LessThan(corners.Count / 4).And.Length.GreaterThan(0));
            Assert.That(simpler.Length % 3, Is.Zero);
            Assert.That(Enumerable.Range(0, simpler.Length / 3)
                .All(i => simpler.Skip(i * 3).Take(3).Distinct().Count() == 3));
        }
    }
}
