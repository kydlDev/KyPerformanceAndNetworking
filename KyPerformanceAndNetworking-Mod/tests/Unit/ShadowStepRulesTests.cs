// ShadowStepRulesTests.cs - Which detail step throws the shadow?

using KyPerformanceAndNetworking.Features.Drawing.Domain;
using NUnit.Framework;

namespace KyPerformanceAndNetworking.Tests.Unit;

[TestFixture]
public class ShadowStepRulesTests
{
    [Test]
    public void Of_SimplestThatCasts()
    {
        Assert.That(ShadowStepRules.Of(0, new[] { true, true }), Is.EqualTo(1), "a stone wall: 12 instead of 420");
        Assert.That(ShadowStepRules.Of(0, new[] { true, true, true }), Is.EqualTo(2), "an iron pole has three");
        Assert.That(ShadowStepRules.Of(0, new[] { true, true, false }), Is.EqualTo(1), "the last one throws none");
    }

    [Test]
    public void Of_NoneBetter_StaysWithTheDrawnOne()
    {
        Assert.That(ShadowStepRules.Of(0, new[] { true, false }), Is.Zero, "an iron floor: far away it throws none");
        Assert.That(ShadowStepRules.Of(0, new[] { true }), Is.Zero, "only one step");
        Assert.That(ShadowStepRules.Of(1, new[] { true, true }), Is.EqualTo(1), "never a finer one");
        Assert.That(ShadowStepRules.Of(0, new[] { false, true }), Is.Zero, "what is drawn throws its own shadow");
    }
}
