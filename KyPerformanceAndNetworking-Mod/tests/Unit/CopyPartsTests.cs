// CopyPartsTests.cs - unit tests: which parts of a place a lighter copy needs, and which places are ahead (STR-24 to
// 26).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CopyPartsTests
{
    // 0 village, 1 house, 2 chest in it, 3 lid of the chest, 4 creature, 5 its weapon
    private static readonly int[] Above = { CopyParts.Top, 0, 1, 2, 0, 4 };
    private static readonly int[] Unused = { 2, 4 };

    [Test]
    public void UnusedParts_Go_WithEverythingBelowThem()
    {
        Assert.That(CopyParts.WithoutUnused(Above, Unused, new (int, int)[0]),
            Is.EqualTo(new[] { true, true, false, false, false, false }));
    }

    [Test]
    public void APartSomebodyPointsAt_StaysWhole()
    {
        Assert.That(CopyParts.WithoutUnused(Above, Unused, new[] { (0, 3) }),
            Is.EqualTo(new[] { true, true, true, true, false, false }));
    }

    [Test]
    public void APartThatStays_CanKeepTheNextOne_InAnyOrder()
    {
        Assert.That(CopyParts.WithoutUnused(Above, Unused, new[] { (3, 5), (1, 2) }), Is.All.True);
    }

    [Test]
    public void APartThatGoes_KeepsNothing()
    {
        Assert.That(CopyParts.WithoutUnused(Above, Unused, new[] { (2, 5), (4, 3) }),
            Is.EqualTo(new[] { true, true, false, false, false, false }));
    }

    [Test]
    public void OnlyWanted_KeepsTheWayUp()
    {
        Assert.That(CopyParts.OnlyWanted(Above, new[] { 3 }),
            Is.EqualTo(new[] { true, true, true, true, false, false }));
        Assert.That(CopyParts.OnlyWanted(Above, new int[0]),
            Is.EqualTo(new[] { true, false, false, false, false, false }));
    }

    [TestCase(0f, 100f, 0f, 10f, 10f, TestName = "StraightAhead_ByTime")]
    [TestCase(79f, 100f, 0f, 10f, 10f, TestName = "BesideTheWay_Counts")]
    [TestCase(81f, 100f, 0f, 10f, PlacesInReach.Never, TestName = "TooFarToTheSide_Never")]
    [TestCase(0f, -1f, 0f, 10f, PlacesInReach.Never, TestName = "BehindHim_Never")]
    [TestCase(0f, 321f, 0f, 100f, PlacesInReach.Never, TestName = "TooFarAway_Never")]
    [TestCase(0f, 241f, 0f, 4f, PlacesInReach.Never, TestName = "MoreThanAMinuteAway_Never")]
    [TestCase(0f, 100f, 0f, 2.9f, PlacesInReach.Never, TestName = "StandingAlmostStill_IsNoJourney")]
    [TestCase(0f, 100f, 0f, 201f, PlacesInReach.Never, TestName = "APortal_IsNoJourney")]
    [TestCase(100f, 0f, 20f, 0f, 5f, TestName = "ToTheEast")]
    public void Seconds_UntilThePlace(float east, float north, float speedEast, float speedNorth, float expected)
    {
        Assert.That(PlacesInReach.Seconds(east, north, speedEast, speedNorth), Is.EqualTo(expected).Within(0.001f));
    }
}
