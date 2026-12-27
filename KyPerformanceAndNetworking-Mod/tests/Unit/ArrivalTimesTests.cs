// ArrivalTimesTests.cs - unit tests: what a loading screen waited for (STR-17).

using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ArrivalTimesTests
{
    [Test]
    public void Text_TellsTheFirstTimeOfEachPart()
    {
        var times = new ArrivalTimes();
        times.Begin(100d);
        times.Reached("ground", 102.5d);
        times.Reached("ground", 104d);
        times.Reached("animals", 105d);
        times.Created(400, 40d);
        times.Created(200, 60d);
        Assert.That(times.Text(105.5d), Is.EqualTo("5.5 s (ground 2.5, animals 5.0); 600 objects in 2 runs took 0.1 " +
                                                   "s"));
    }

    [Test]
    public void Begin_ForgetsTheScreenBefore()
    {
        var times = new ArrivalTimes();
        times.Begin(0d);
        times.Reached("ground", 1d);
        times.Created(5, 5d);
        times.Begin(10d);
        Assert.That(times.Text(12d), Is.EqualTo("2.0 s (); 0 objects in 0 runs took 0.0 s"));
    }
}
