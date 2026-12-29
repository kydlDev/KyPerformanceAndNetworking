// QuietRulesTests.cs - unit tests: what of a bird, a fish or a leaning creature is told, and when (NET-44, NET-45).

using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class QuietRulesTests
{
    [TestCase(0.1d, 39f, true, TestName = "ABird_NearAnotherPlayer_IsAlwaysTold")]
    [TestCase(0.1d, 40f, false, TestName = "ABird_FarFromEverybody_Waits")]
    [TestCase(0.4d, 40f, true, TestName = "ABird_FarFromEverybody_IsToldAFewTimesASecond")]
    public void TellsBird_Cases(double seconds, float metres, bool expected)
    {
        Assert.That(QuietRules.TellsBird(seconds, metres), Is.EqualTo(expected));
    }

    [TestCase(0.3d, 0.1f, 0f, 10f, true, TestName = "AFish_NearAnotherPlayer_IsToldLikeAnItem")]
    [TestCase(0.1d, 0.1f, 0f, 10f, false, TestName = "AFish_NearAnotherPlayer_WaitsLikeAnItem")]
    [TestCase(0.3d, 1f, 0f, 90f, false, TestName = "AFish_FarFromEverybody_Waits")]
    [TestCase(0.1d, 0.1f, 2f, 90f, true, TestName = "AFish_ThatIsPulled_IsToldAtOnce")]
    [TestCase(0.4d, 0.1f, 0f, 90f, true, TestName = "AFish_FarFromEverybody_IsToldAFewTimesASecond")]
    public void TellsFish_Cases(double seconds, float moved, float faster, float metres, bool expected)
    {
        Assert.That(QuietRules.TellsFish(seconds, moved, faster, metres), Is.EqualTo(expected));
    }

    [TestCase(0.9f, false, false, false, TestName = "ATilt_NobodyCanSee_Waits")]
    [TestCase(1f, false, false, true, TestName = "ATilt_ThatCanBeSeen_IsTold")]
    [TestCase(0.2f, true, false, true, TestName = "StandingUprightAgain_IsTold")]
    [TestCase(0f, true, true, false, TestName = "StillUpright_IsNotToldAgain")]
    [TestCase(0.2f, false, true, false, TestName = "HardlyLeaning_Waits")]
    public void TellsTilt_Cases(float degrees, bool upright, bool toldUpright, bool expected)
    {
        Assert.That(QuietRules.TellsTilt(degrees, upright, toldUpright), Is.EqualTo(expected));
    }
}
