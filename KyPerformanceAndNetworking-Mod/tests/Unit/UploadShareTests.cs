// UploadShareTests.cs - unit tests: the upload is shared by need and finds its own limit (NET-04).

using System;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class UploadShareTests
{
    private const double Limit = 1000000d;

    [TestCase(10, 0)]
    [TestCase(10, 1)]
    [TestCase(10, 10)]
    [TestCase(1, 1)]
    public void Divide_AlwaysGivesOutExactlyTheTotal(int players, int waiting)
    {
        (double idle, double share) = UploadShare.Divide(Limit, players, waiting);
        Assert.That(idle * (players - waiting) + share * waiting, Is.EqualTo(Limit).Within(0.01d));
        Assert.That(idle, Is.GreaterThan(0d));
    }

    [Test]
    public void Divide_OneWaitingPlayerGetsWhatTheIdleOnesLeave()
    {
        (_, double share) = UploadShare.Divide(Limit, 10, 1);
        Assert.That(share, Is.EqualTo(775000d).Within(0.01d));
    }

    [Test]
    public void Look_OneBadLineIsHisOwnMatter()
    {
        var upload = new UploadShare();
        Assert.That(upload.Look(0d, Limit, 10, 1, 900000d), Is.EqualTo(Limit));
    }

    [Test]
    public void Look_DelayForMany_FindsAnUploadSmallerThanTheSetting()
    {
        const double RealUpload = 400000d;
        var upload = new UploadShare();
        double total = Limit;
        double sum = 0d;
        const int Looks = 2400;
        for (int i = 1; i <= Looks; i++)
        {
            bool full = total > RealUpload;
            total = upload.Look(i * 0.25d, Limit, 10, full ? 10 : 0, Math.Min(total, RealUpload));
            sum += i > 40 ? total : 0d;
        }

        // it tries a little more every few seconds, so it stays close below the real upload
        Assert.That(sum / (Looks - 40), Is.InRange(RealUpload * 0.85d, RealUpload * 1.02d));
    }

    [Test]
    public void Look_NeverAboveTheSettingAndNeverNothing()
    {
        var upload = new UploadShare();
        double total = Limit;
        for (int i = 0; i < 200; i++)
        {
            total = upload.Look(i, Limit, 4, 4, 1000d);
        }

        Assert.That(total, Is.EqualTo(131072d));
        Assert.That(upload.Look(500d, 50000d, 4, 0, 1000d), Is.EqualTo(50000d));
    }
}
