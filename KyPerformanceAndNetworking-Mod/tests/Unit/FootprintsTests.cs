// FootprintsTests.cs - unit tests: which spots are taken (REN-18).

using KyPerformanceAndNetworking.Features.FarView.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

/// <summary>Unit tests: which spots are taken (REN-18).</summary>
[TestFixture]
internal sealed class FootprintsTests
{
    [TestCase(0f, 0f, true)]
    [TestCase(2f, 0f, true)]
    [TestCase(2.1f, 0f, false)]
    [TestCase(1.5f, 1.5f, false)]
    [TestCase(10f, 10.5f, true)]
    public void ASpot_IsTakenInsideACircle(float east, float north, bool expected)
    {
        var taken = new Footprints();
        taken.Add(0f, 0f, 2f);
        taken.Add(10f, 10f, 1f);
        Assert.That(taken.Covers(east, north), Is.EqualTo(expected));
    }

    [Test]
    public void WithNothingThere_NoSpotIsTaken()
    {
        Assert.That(new Footprints().Covers(0f, 0f), Is.False);
    }
}
