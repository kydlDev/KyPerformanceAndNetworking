// WaterBoxTests.cs - unit tests: water is left out only when all the ground is above its waves (REN-31).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WaterBoxTests
{
    private const float Water = 30f;

    [Test]
    public void DeepWater_HasRoomForTheHighestWave_AndLandForNone()
    {
        (float up, float down) = WaterBox.Waves(new[] { 0f, 40f, 0f, 0f });
        Assert.That(up, Is.GreaterThan(18.6f));
        Assert.That(down, Is.GreaterThan(4.6f));
        Assert.That(WaterBox.Waves(new[] { 0f, 0f, 0f, 0f }), Is.EqualTo((WaterBox.Reserve, WaterBox.Reserve)));
    }

    [TestCase(40f, true, Description = "a hill")]
    [TestCase(31f, false, Description = "just above the water")]
    [TestCase(20f, false, Description = "below the water")]
    public void OnePointOfTheGround_IsEnoughToShowIt(float lowest, bool buried)
    {
        List<float> ground = Enumerable.Repeat(50f, 100).ToList();
        ground[37] = lowest;
        Assert.That(WaterBox.IsBuried(ground, 0f, Water, WaterBox.Reserve), Is.EqualTo(buried));
    }

    [Test]
    public void UnknownGround_ShowsIt_AndTheBaseOfTheGroundCounts()
    {
        Assert.That(WaterBox.IsBuried(new List<float>(), 0f, Water, 1f), Is.False);
        Assert.That(WaterBox.IsBuried(new List<float> { 10f }, 30f, Water, 1f), Is.True);
    }
}
