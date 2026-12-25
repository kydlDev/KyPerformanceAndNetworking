// CellRulesTests.cs - unit tests: when far buildings are drawn as one block (REN-02).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CellRulesTests
{
    [Test]
    public void CellOf_AlsoLeftOfZero()
    {
        Assert.That(CellRules.CellOf(-0.5f, 5000f, 16f), Is.EqualTo((-1, 312, 1)));
    }

    [Test]
    public void Distance_ToTheNearestSide()
    {
        Assert.That(CellRules.Distance((0, 0, 0), 8f, 8f, 8f), Is.Zero);
        Assert.That(CellRules.Distance((0, 0, 0), 26f, 8f, 8f), Is.EqualTo(10f));
        Assert.That(CellRules.Distance((0, 0, 0), -3f, -4f, 8f), Is.EqualTo(5f));
    }

    [Test]
    public void IsOne_DoesNotSwapBackAndForthAtTheBorder()
    {
        Assert.That(CellRules.IsOne(false, false, 28f), Is.False);
        Assert.That(CellRules.IsOne(false, true, 28f), Is.True);
        Assert.That(CellRules.IsOne(false, true, 24f), Is.False);
        Assert.That(CellRules.IsOne(false, false, 31f), Is.True);
        Assert.That(CellRules.IsOne(true, false, 0f), Is.True, "the finest models are good enough everywhere");
        Assert.That(CellRules.IsNear(false, 31f), Is.False);
        Assert.That(CellRules.IsNear(false, 29f), Is.True);
        Assert.That(CellRules.IsNear(true, 34f), Is.True);
        Assert.That(CellRules.IsNear(true, 36f), Is.False);
        Assert.That(CellRules.DetailDistance(true), Is.LessThan(CellRules.DetailDistance(false)));
    }

    [TestCase(20, 10d, 50f, true)]
    [TestCase(5, 10d, 50f, false)]
    [TestCase(20, 2d, 50f, false)]
    [TestCase(20, 10d, 10f, true)]
    public void MayBuild_ManyQuietFarPieces(int pieces, double quiet, float distance, bool expected)
    {
        Assert.That(CellRules.MayBuild(pieces, quiet, distance), Is.EqualTo(expected));
    }

    [Test]
    public void DetailStep_LikeTheEngine()
    {
        float[] steps = { 0.5f, 0.1f, 0.01f };
        Assert.That(CellRules.DetailStep(4f, 2f, 0.6f, 1f, steps), Is.Zero);
        Assert.That(CellRules.DetailStep(4f, 20f, 0.6f, 1f, steps), Is.EqualTo(1));
        Assert.That(CellRules.DetailStep(4f, 20f, 0.6f, 8f, steps), Is.Zero, "a high setting for details");
        Assert.That(CellRules.DetailStep(0.1f, 500f, 0.6f, 1f, steps), Is.EqualTo(2), "never nothing");
    }

    [TestCase(60f, 10f, true)]
    [TestCase(20f, 10f, false)]
    [TestCase(5f, 10f, false)]
    public void GivesWay_OnlyToAClearlyNearerOne(float built, float wanted, bool expected)
    {
        Assert.That(CellRules.GivesWay(built, wanted), Is.EqualTo(expected));
    }
}
