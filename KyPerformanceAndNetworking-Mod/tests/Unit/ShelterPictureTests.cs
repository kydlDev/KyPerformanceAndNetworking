// ShelterPictureTests.cs - unit tests: when the picture from above is made again (REN-38).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ShelterPictureTests
{
    [TestCase(0f, 0f, false, 1d, false, TestName = "StandingStill_KeepsThePicture")]
    [TestCase(5.9f, 2.9f, false, 9d, false, TestName = "AFewSteps_KeepThePicture")]
    [TestCase(6f, 0f, false, 1d, true, TestName = "AfterAWalk_ItIsMadeAgain")]
    [TestCase(0f, 3f, false, 1d, true, TestName = "OnAnotherFloor_ItIsMadeAgain")]
    [TestCase(0f, 0f, true, 1d, true, TestName = "ARoofThatCameOrWent_MakesItAgain")]
    [TestCase(0f, 0f, false, 10d, true, TestName = "AfterTenSeconds_ItIsMadeAgain")]
    [TestCase(0f, 0f, false, double.PositiveInfinity, true, TestName = "TheFirstOne_IsMade")]
    public void IsNeeded_Cases(float walked, float climbed, bool pieces, double age, bool expected)
    {
        Assert.That(ShelterPicture.IsNeeded(walked, climbed, pieces, age), Is.EqualTo(expected));
    }
}
