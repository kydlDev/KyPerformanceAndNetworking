// FrameTimesTests.cs - unit tests: the numbers of the minute report (FND-08).

using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FrameTimesTests
{
    [Test]
    public void Take_TheUsualFrameAndTheBadOnes()
    {
        var times = new FrameTimes();
        for (int i = 0; i < 1000; i++)
        {
            times.Add(i % 100 == 0 ? 80f : 10f);
        }

        (int frames, float usual, float bad, float worst) = times.Take();
        Assert.That(frames, Is.EqualTo(1000));
        Assert.That(usual, Is.EqualTo(10f));
        Assert.That(bad, Is.EqualTo(80f));
        Assert.That(worst, Is.EqualTo(80f));
        Assert.That(times.Take().Frames, Is.Zero, "they start again");
    }

    [Test]
    public void Add_MoreFramesThanFit()
    {
        var times = new FrameTimes();
        for (int i = 0; i < FrameTimes.Most + 10; i++)
        {
            times.Add(5f);
        }

        Assert.That(times.Take().Frames, Is.EqualTo(FrameTimes.Most));
    }

    [Test]
    public void Lines_OnlyTheLastOnes()
    {
        var lines = new LastLines();
        for (int i = 0; i < LastLines.Most + 5; i++)
        {
            lines.Add($"{i}");
        }

        Assert.That(lines.All, Has.Count.EqualTo(LastLines.Most));
        Assert.That(lines.All.First(), Is.EqualTo("5"));
    }
}
