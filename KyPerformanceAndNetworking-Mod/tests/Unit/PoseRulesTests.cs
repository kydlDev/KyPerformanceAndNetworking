// PoseRulesTests.cs - unit tests: which ready pose a far figure shows (CRW-03).

using System.Linq;
using KyPerformanceAndNetworking.Features.Figures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: which ready pose a far figure shows (CRW-03).</summary>
[TestFixture]
internal sealed class PoseRulesTests
{
    [Test]
    public void Gait_FollowsTheSpeed()
    {
        Assert.That(PoseRules.Of(0f), Is.EqualTo(Gait.Stands));
        Assert.That(PoseRules.Of(1.5f), Is.EqualTo(Gait.Walks));
        Assert.That(PoseRules.Of(6f), Is.EqualTo(Gait.Runs));
    }

    [Test]
    public void EveryPose_ComesOnceInAMovement_InItsOrder()
    {
        int[] poses = Enumerable.Range(0, PoseRules.Poses).Select(i => PoseRules.At(7d + (i + 0.5d) / PoseRules.Poses))
            .ToArray();
        Assert.That(poses, Is.EqualTo(Enumerable.Range(0, PoseRules.Poses)));
        Assert.That(PoseRules.At(0.9999999d), Is.EqualTo(PoseRules.Poses - 1));
        Assert.That(PoseRules.At(1d), Is.EqualTo(0));
    }

    [Test]
    public void AtTheBorder_AFigureKeepsItsKind()
    {
        Assert.That(PoseRules.IsFar(false, 47f), Is.False);
        Assert.That(PoseRules.IsFar(true, 47f), Is.True);
        Assert.That(PoseRules.IsFar(true, 44f), Is.False);
        Assert.That(PoseRules.IsFar(false, 51f), Is.True);
    }
}
