// HearingRulesTests.cs - Which sounds may pause without anybody hearing it? (SIM-20)

using KyPerformanceAndNetworking.Features.Ambience.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class HearingRulesTests
{
    [TestCase(0, false, false)]
    [TestCase(HearingRules.MostEqual - 1, false, false)]
    [TestCase(HearingRules.MostEqual, false, true)]
    [TestCase(HearingRules.MostEqual - 1, true, true, Description = "it does not begin and stop at the border")]
    [TestCase(HearingRules.MostEqual - 4, true, true)]
    [TestCase(HearingRules.MostEqual - 5, true, false)]
    public void IsOneTooMany_OnlyTheNearestPlay(int rank, bool paused, bool expected)
    {
        Assert.That(HearingRules.IsOneTooMany(rank, paused), Is.EqualTo(expected));
    }

    [TestCase(true, 0f, true)]
    [TestCase(true, 0.01f, false, Description = "it still fades out")]
    [TestCase(false, 0f, false, Description = "the game wants to hear it again")]
    [TestCase(false, 1f, false)]
    public void IsSilenced_OnlyWhatNobodyHears(bool turnedDown, float volume, bool expected)
    {
        Assert.That(HearingRules.IsSilenced(turnedDown, volume), Is.EqualTo(expected));
    }

    [TestCase(10f, 10f, false, false)]
    [TestCase(11.4f, 10f, false, false)]
    [TestCase(11.6f, 10f, false, true)]
    [TestCase(10.6f, 10f, true, true)]
    [TestCase(10.4f, 10f, true, false)]
    public void Pauses_BeyondItsReach(float distance, float reach, bool paused, bool expected)
    {
        Assert.That(HearingRules.Pauses(distance, reach, paused), Is.EqualTo(expected));
    }
}
