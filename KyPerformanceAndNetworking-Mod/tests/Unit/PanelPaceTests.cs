// PanelPaceTests.cs - unit tests: when a window is filled again (SIM-24).

using KyPerformanceAndNetworking.Features.Panels.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PanelPaceTests
{
    [Test]
    public void First_IsDue()
    {
        Assert.That(new PanelPace().Due(0, 0d), Is.True);
    }

    [Test]
    public void Unchanged_TenTimesASecond()
    {
        var pace = new PanelPace();
        int filled = 0;
        for (int frame = 0; frame < 600; frame++)
        {
            filled += pace.Due(5, frame / 60d) ? 1 : 0;
        }

        Assert.That(filled, Is.InRange(80, 101), "ten seconds with 60 frames each");
    }

    [Test]
    public void Changed_AtOnce()
    {
        var pace = new PanelPace();
        pace.Due(5, 1d);
        Assert.That(pace.Due(5, 1.01d), Is.False);
        Assert.That(pace.Due(6, 1.02d), Is.True);
        Assert.That(pace.Due(5, 1.03d), Is.True, "and back");
    }

    [Test]
    public void Void_IsDueAtOnce()
    {
        var pace = new PanelPace();
        pace.Due(5, 1d);
        pace.Void();
        Assert.That(pace.Due(5, 1.01d), Is.True);
    }

    [Test]
    public void ClockWentBack_IsDue()
    {
        var pace = new PanelPace();
        pace.Due(5, 100d);
        Assert.That(pace.Due(5, 1d), Is.True);
    }

    [Test]
    public void Mix_TellsOrderAndAnswersApart()
    {
        Assert.That(PanelPace.Mix(1, 2), Is.EqualTo(399));
        Assert.That(PanelPace.Mix(1, true), Is.EqualTo(396));
        Assert.That(PanelPace.Mix(1, 2), Is.Not.EqualTo(PanelPace.Mix(2, 1)));
        Assert.That(PanelPace.Mix(7, true), Is.Not.EqualTo(PanelPace.Mix(7, false)));
    }
}
