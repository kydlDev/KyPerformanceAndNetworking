// CatchUpPaceTests.cs - unit tests: what is missing beside the player comes in small parts in every frame (STR-28).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CatchUpPaceTests
{
    private const int City = CatchUpPace.Huge + 1;

    private CatchUpPace _pace;

    [SetUp]
    public void SetUp()
    {
        _pace = new CatchUpPace();
    }

    [Test]
    public void AFastPc_TakesMoreAndMore_ButNeverMoreThanTheMost()
    {
        for (int i = 0; i < 100; i++)
        {
            _pace.Look(4d, true, City);
        }

        Assert.That(_pace.EveryFrame, Is.True);
        Assert.That(_pace.Ms, Is.EqualTo(CatchUpPace.MostMs));
    }

    [TestCase(8d, City, 60d)]
    [TestCase(12d, City, 60d)]
    [TestCase(3d, CatchUpPace.Huge, 90d)]
    [TestCase(8.5d, CatchUpPace.Huge, 90d)]
    public void TheFrames_StayAboveTheLeastOfThisBase(double without, int objects, double least)
    {
        double frame = without;
        for (int i = 0; i < 200; i++)
        {
            _pace.Look(frame, true, objects);
            frame = without + _pace.Ms;
            Assert.That(i < 10 || frame < 1000d / least, Is.True, $"run {i}: {frame} ms");
        }
    }

    [TestCase(City, CatchUpPace.LeastMs)]
    [TestCase(CatchUpPace.Huge, CatchUpPace.LeastUsualMs)]
    public void ASlowPc_StillGetsTheLeast_SoNobodyRunsOutOfHisFloor(int objects, double least)
    {
        for (int i = 0; i < 50; i++)
        {
            _pace.Look(40d, true, objects);
        }

        Assert.That(_pace.EveryFrame, Is.True);
        Assert.That(_pace.Ms, Is.EqualTo(least));
    }

    [Test]
    public void NothingIsMissingBesideHim_ThePaceOfTheGame()
    {
        _pace.Look(9d, true, City);
        _pace.Look(9d, false, City);
        Assert.That(_pace.EveryFrame, Is.False);
        Assert.That(_pace.Ms, Is.EqualTo(CatchUpPace.StartMs));
    }
}
