// SaveLeadTests.cs - unit tests: when a world save is prepared, and how much of a frame that takes (SAV-02).

using KyPerformanceAndNetworking.Features.Saving.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SaveLeadTests
{
    [TestCase(21d, false)]
    [TestCase(20d, true)]
    [TestCase(0.1d, true)]
    [TestCase(0d, false)]
    [TestCase(-5d, false)]
    public void It_Begins_TwentySecondsBeforeTheSave(double left, bool expected)
    {
        Assert.That(SaveLead.Begins(left), Is.EqualTo(expected));
    }

    [Test]
    public void ASmallWorld_TakesTheUsualShare()
    {
        Assert.That(SaveLead.Share(10000, 100d, 20d, 1d / 60d), Is.EqualTo(SaveLead.FrameMs));
    }

    [Test]
    public void ALargeWorld_TakesMore_ButNeverMoreThanTheMost()
    {
        // 18 s of 60 frames for 200,000 objects at 100 a millisecond
        Assert.That(SaveLead.Share(200000, 100d, 20d, 1d / 60d), Is.EqualTo(2000d / 1080d).Within(0.01d));
        Assert.That(SaveLead.Share(5000000, 100d, 20d, 1d / 60d), Is.EqualTo(SaveLead.MostMs));
        Assert.That(SaveLead.Share(200000, 100d, 1d, 1d / 60d), Is.EqualTo(SaveLead.MostMs), "too late");
        Assert.That(SaveLead.Share(200000, 0d, 20d, 0d), Is.EqualTo(SaveLead.MostMs).Or.EqualTo(SaveLead.FrameMs));
    }
}
