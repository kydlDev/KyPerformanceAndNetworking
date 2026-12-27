// CatchUpPaceTests.cs - unit tests: the rest of a base comes in every frame that has time for it (STR-28).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CatchUpPaceTests
{
    private CatchUpPace _pace;

    [SetUp]
    public void SetUp()
    {
        _pace = new CatchUpPace();
    }

    [Test]
    public void AFastPc_UsesEveryFrame_AndNeverMoreThanTheMost()
    {
        for (int i = 0; i < 100; i++)
        {
            _pace.Look(9d, true, false);
        }

        Assert.That(_pace.EveryFrame, Is.True);
        Assert.That(_pace.Ms, Is.EqualTo(CatchUpPace.MostMs));
    }

    [TestCase(8d)]
    [TestCase(9.5d)]
    public void TheFrames_StayAboveSixtyASecond(double without)
    {
        double frame = without;
        for (int i = 0; i < 200; i++)
        {
            _pace.Look(frame, true, false);
            frame = without + (_pace.EveryFrame ? _pace.Ms : 0d);
            Assert.That(frame, Is.LessThan(1000d / 60d), $"run {i}");
        }
    }

    [TestCase(3d)]
    [TestCase(5.5d)]
    public void WithFewerObjects_TheFramesStayAboveNinetyASecond(double without)
    {
        double frame = without;
        for (int i = 0; i < 200; i++)
        {
            _pace.Look(frame, true, false, CatchUpPace.Huge);
            frame = without + (_pace.EveryFrame ? _pace.Ms : 0d);
            Assert.That(frame, Is.LessThan(1000d / 90d), $"run {i}");
        }
    }

    [Test]
    public void ASlowPc_KeepsThePaceOfTheGame()
    {
        _pace.Look(15d, true, false);
        Assert.That(_pace.EveryFrame, Is.False);
    }

    [Test]
    public void LateFrames_LessAndLess_ThenThePaceOfTheGame()
    {
        _pace.Look(9d, true, false);
        _pace.Look(20d, true, false);
        Assert.That(_pace.EveryFrame, Is.True);
        Assert.That(_pace.Ms, Is.LessThan(CatchUpPace.StartMs));
        _pace.Look(20d, true, true);
        Assert.That(_pace.EveryFrame, Is.False, "beside the player the longer runs bring more");
    }

    [Test]
    public void NothingMuchWaits_ThePaceOfTheGame()
    {
        _pace.Look(9d, true, false);
        _pace.Look(9d, false, false);
        Assert.That(_pace.EveryFrame, Is.False);
    }
}
