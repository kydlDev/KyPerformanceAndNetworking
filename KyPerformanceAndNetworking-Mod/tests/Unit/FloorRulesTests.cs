// FloorRulesTests.cs - unit tests: who stood on a floor, how long it is waited for, and who is held up (STR-37).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FloorRulesTests
{
    // ground at 40, water at 30: a floor counts from 60 cm above the ground
    [TestCase(40f, 40f, false)]
    [TestCase(40.6f, 40f, false)]
    [TestCase(40.7f, 40f, true)]
    [TestCase(55f, 40f, true)]
    // a cellar: its floor is the ground there
    [TestCase(36f, 36f, false)]
    // the sea, ground at 10: a swimmer, and somebody on a deck
    [TestCase(29f, 10f, false)]
    [TestCase(30.2f, 10f, false)]
    [TestCase(31f, 10f, true)]
    public void AFloor_IsAboveGroundAndWater(float height, float ground, bool floor)
    {
        Assert.That(FloorRules.IsOnFloor(height, ground, 30f), Is.EqualTo(floor));
    }

    [TestCase(true, 0d, true)]
    [TestCase(true, 2.9d, true)]
    [TestCase(true, 3d, false)]
    [TestCase(false, 3d, true)]
    [TestCase(false, 19.9d, true)]
    [TestCase(false, 20d, false)]
    public void AMissingFloor_IsWaitedFor_LongerWhenNobodyIsSure(bool sure, double seconds, bool waits)
    {
        Assert.That(FloorRules.Waits(sure, seconds), Is.EqualTo(waits));
    }

    [TestCase(1d, true, 0.5f, 0f, true)]
    [TestCase(9.9d, true, 5f, 1.4f, true)]
    // too late, everything is there, not sunk yet, walked over the edge himself
    [TestCase(10d, true, 0.5f, 0f, false)]
    [TestCase(1d, false, 0.5f, 0f, false)]
    [TestCase(1d, true, 0.3f, 0f, false)]
    [TestCase(1d, true, -1f, 0f, false)]
    [TestCase(1d, true, 0.5f, 1.5f, false)]
    public void WhoSinksStraightDown_IsPutBack(double seconds, bool mayCome, float down, float aside, bool back)
    {
        Assert.That(FloorRules.PutsBack(seconds, mayCome, down, aside), Is.EqualTo(back));
    }
}
