// TreeRuleTests.cs - unit tests: where a kind of tree may stand (REN-18), poses of fights (CRW-03).

using KyPerformanceAndNetworking.Features.FarView.Domain;
using KyPerformanceAndNetworking.Features.Figures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: where a kind of tree may stand (REN-18), poses of fights (CRW-03).</summary>
[TestFixture]
internal sealed class TreeRuleTests
{
    [TestCase(5f, 1f, 1000f, true)]
    [TestCase(0.5f, 1f, 1000f, false)]
    [TestCase(1f, 1f, 1000f, true)]
    [TestCase(101f, 1f, 1000f, false)]
    [TestCase(5f, 0.85f, 1000f, false)]
    [TestCase(5f, 0.9f, 1000f, true)]
    [TestCase(5f, 1f, 499f, false)]
    [TestCase(5f, 1f, 8001f, false)]
    public void ATree_StandsInsideAllLimits(float altitude, float level, float fromMiddle, bool expected)
    {
        var rule = new TreeRule(1f, 100f, 0f, 30f, 500f, 8000f);
        Assert.That(rule.Allows(new TreeGround(altitude, level, fromMiddle)), Is.EqualTo(expected));
    }

    [Test]
    public void ADistanceOfZero_IsNoLimit()
    {
        var rule = new TreeRule(-1000f, 1000f, 0f, 90f, 0f, 0f);
        Assert.That(rule.Allows(new TreeGround(0f, 1f, 20000f)), Is.True);
    }

    [TestCase(-0.1d, 0)]
    [TestCase(0.5d, 8)]
    [TestCase(1d, 15)]
    [TestCase(7.3d, 15)]
    public void ABlow_StaysAtItsEnd(double phase, int expected)
    {
        Assert.That(PoseRules.Once(phase), Is.EqualTo(expected));
    }

    [Test]
    public void AFight_HasPosesOfItsOwn()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PoseRules.Motion(Gait.Runs, 0), Is.EqualTo((int)Gait.Runs));
            Assert.That(PoseRules.Motion(Gait.Runs, 98765), Is.EqualTo(98765));
        }
    }
}
