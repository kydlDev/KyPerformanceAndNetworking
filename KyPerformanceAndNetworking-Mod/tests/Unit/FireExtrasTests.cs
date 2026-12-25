// FireExtrasTests.cs - unit tests: near fires are complete, far ones keep their main flame (REN-14).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FireExtrasTests
{
    private const float Tangent = 0.637f;

    [TestCase(0.05f, 11f, false, Description = "sparks of a near fire")]
    [TestCase(0.05f, 13f, true, Description = "sparks farther away")]
    [TestCase(0.25f, 13f, true, Description = "small flames")]
    [TestCase(1f, 13f, false, Description = "large flames")]
    [TestCase(0f, 60f, false, Description = "the main flame stays")]
    public void MayRest_OnlySmallExtrasFarAway(float grain, float distance, bool expected)
    {
        Assert.That(FireExtras.MayRest(false, grain, distance, Tangent), Is.EqualTo(expected));
    }
}
