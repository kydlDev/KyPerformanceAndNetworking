// FireCrowdTests.cs - unit tests: how bright one fire is among many and far away (REN-40).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FireCrowdTests
{
    private const float Close = 0.005f;

    [TestCase(1, 1f)]
    [TestCase(10, 1f)]
    [TestCase(20, 0.707f)]
    [TestCase(40, 0.5f)]
    [TestCase(100, 0.316f)]
    [TestCase(1000, 0.1f)]
    public void AFireAmongMany_KeepsTheRootOfTenThroughTheirNumber(int fires, float expected)
    {
        Assert.That(FireCrowd.Share(fires, 500), Is.EqualTo(expected).Within(Close));
    }

    [Test]
    public void AllTogether_NeverGetDarker_WithOneFireMore()
    {
        for (int fires = 1; fires < 2000; fires++)
        {
            Assert.That((fires + 1) * FireCrowd.Share(fires + 1, 5000),
                Is.GreaterThan(fires * FireCrowd.Share(fires, 5000)), $"{fires} fires");
        }
    }

    [TestCase(9, 0.6f)]
    [TestCase(10, 0.1f)]
    public void TheNearestTen_KeepMost(int rank, float expected)
    {
        Assert.That(FireCrowd.Share(1000, rank), Is.EqualTo(expected).Within(Close));
    }

    [TestCase(0f, 1f)]
    [TestCase(40f, 1f)]
    [TestCase(70f, 0.75f)]
    [TestCase(100f, 0.5f)]
    [TestCase(125f, 0.25f)]
    [TestCase(150f, 0f)]
    [TestCase(900f, 0f)]
    public void TheGlow_FadesFromFortyMetresOn(float metres, float expected)
    {
        Assert.That(FireCrowd.Glow(metres, 11), Is.EqualTo(expected).Within(Close));
    }

    [TestCase(130f, 1f)]
    [TestCase(140f, 0.5f)]
    [TestCase(150f, 0f)]
    public void TheFlame_FadesFrom130MetresOn(float metres, float expected)
    {
        Assert.That(FireCrowd.Flame(metres, 11), Is.EqualTo(expected).Within(Close));
    }

    [Test]
    public void AFewFires_NeverGoOffCompletely()
    {
        Assert.That(FireCrowd.Flame(400f, 10), Is.EqualTo(1f));
        Assert.That(FireCrowd.Glow(400f, 10), Is.EqualTo(FireCrowd.LonelyGlow));
    }

    [TestCase(0.1f, 2, true)]
    [TestCase(0.1f, 3, false)]
    [TestCase(0.3f, 50, true)]
    [TestCase(0.29f, 50, false)]
    public void ShadowsOfLamps_StayForTheNearestThree_AndForBrightOnes(float share, int rank, bool expected)
    {
        Assert.That(FireCrowd.HasShadows(share, rank), Is.EqualTo(expected));
    }

    [Test]
    public void AChange_TakesTwoSeconds_AndEndsExactly()
    {
        Assert.That(FireCrowd.Glide(1f, 0f, 0.5f), Is.EqualTo(0.75f).Within(Close));
        Assert.That(FireCrowd.Glide(0f, 1f, 0.5f), Is.EqualTo(0.25f).Within(Close));
        Assert.That(FireCrowd.Glide(0.1f, 0.12f, 5f), Is.EqualTo(0.12f).Within(1e-6f));
        Assert.That(FireCrowd.Glide(0.4f, 1f, -1f), Is.EqualTo(0.4f).Within(1e-6f), "a clock that went back");
    }
}
