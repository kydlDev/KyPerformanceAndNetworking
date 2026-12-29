// LandPaceTests.cs - unit tests: new land over several frames, but always finished in time (STR-32).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class LandPaceTests
{
    [TestCase(true, true, 2, true, TestName = "FarLandWhilePlaying_IsSpread")]
    [TestCase(true, true, 1, false, TestName = "LandCloseToThePlayer_IsFinishedAtOnce")]
    [TestCase(true, false, 2, false, TestName = "LandBehindALoadingScreen_IsFinishedAtOnce")]
    [TestCase(false, true, 2, false, TestName = "LandForSomebodyElse_IsTheGamesWork")]
    public void Spreads_Cases(bool full, bool plays, int zones, bool expected)
    {
        Assert.That(LandPace.Spreads(full, plays, zones), Is.EqualTo(expected));
    }

    [TestCase(0, 30, 0d, 0d, true, TestName = "AFrameWithTime_GoesOn")]
    [TestCase(5, 30, 2.1d, 0.001d, false, TestName = "AFrameWithoutTime_Stops")]
    [TestCase(5, 30, 9d, 0.04d, true, TestName = "WhenItIsLate_ItGoesOnAnyway")]
    [TestCase(29, 30, 99d, 0.08d, true, TestName = "AtTheEnd_EverythingIsPlaced")]
    [TestCase(30, 30, 0d, 0d, false, TestName = "WhenAllAreThere_ItStops")]
    public void GoesOn_Cases(int done, int all, double spent, double since, bool expected)
    {
        Assert.That(LandPace.GoesOn(done, all, spent, since), Is.EqualTo(expected));
    }

    [TestCase(20)]
    [TestCase(60)]
    [TestCase(144)]
    public void AllPlants_AreThereBeforeTheNextLand_AtAnyFrameRate(int framesPerSecond)
    {
        const int all = 40;
        int done = 0;
        for (double at = 0d; at < 0.1d + 1d / framesPerSecond; at += 1d / framesPerSecond)
        {
            // every kind takes one millisecond
            for (double spent = 0d; LandPace.GoesOn(done, all, spent, at); spent += 1d)
            {
                done++;
            }
        }

        Assert.That(done, Is.EqualTo(all));
    }
}
