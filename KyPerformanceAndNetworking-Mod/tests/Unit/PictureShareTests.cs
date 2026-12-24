// PictureShareTests.cs - unit tests: only what nobody can see is left out, and nothing blinks (BIO-02, BIO-03).

using System;
using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PictureShareTests
{
    private const float Points = 1080f;
    private static readonly float Tangent = (float)Math.Tan(65d / 2d * Math.PI / 180d);

    [TestCase(0.3f, 400f, true)]
    [TestCase(0.3f, 100f, false)]
    [TestCase(1f, 448f, false)]
    [TestCase(4f, 448f, false)]
    public void Tiny_OnlyAPointOrTwo(float size, float distance, bool goes)
    {
        float share = PictureShare.Of(size, distance, Tangent);
        Assert.That(PictureShare.MayGo(false, share, PictureShare.Tiny), Is.EqualTo(goes), $"{share * Points} points");
        Assert.That(!goes || share * Points < 2f, Is.True);
    }

    [Test]
    public void AtTheBorder_NothingBlinks()
    {
        bool gone = false;
        int changes = 0;
        for (int i = 0; i < 1000; i++)
        {
            float distance = 300f + (float)Math.Sin(i) * 10f;
            bool goes = PictureShare.MayGo(gone, PictureShare.Of(0.54f, distance, Tangent), PictureShare.Tiny);
            changes += goes != gone ? 1 : 0;
            gone = goes;
        }

        Assert.That(changes, Is.LessThanOrEqualTo(1));
    }
}
