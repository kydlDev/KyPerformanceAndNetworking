// SceneCalmTests.cs - unit tests: the scene is looked at when it must (STR-01), markers slide evenly (MOT-08).

using System;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SceneCalmTests
{
    private static readonly (int East, int North, int Distance) Here = (0, 0, 2);

    private static SceneCalm Settled()
    {
        var calm = new SceneCalm();
        calm.MustLook(Here, false, 0d);
        calm.Looked(true);
        return calm;
    }

    [Test]
    public void MustLook_NothingChanged()
    {
        SceneCalm calm = Settled();
        Assert.That(calm.MustLook(Here, false, 0.1d), Is.False);
        Assert.That(calm.MustLook(Here, false, SceneCalm.SafetySeconds), Is.True, "a look for safety");
        Assert.That(calm.WasSafetyLook, Is.True);
    }

    [Test]
    public void MustLook_EveryReason()
    {
        SceneCalm calm = Settled();
        calm.News();
        Assert.That(calm.MustLook(Here, false, 0.1d), Is.True);
        Assert.That(calm.MustLook(Here, false, 0.1d), Is.False);
        Assert.That(calm.MustLook((1, 0, 2), false, 0.1d), Is.True);
        Assert.That(calm.MustLook((1, 0, 3), false, 0.1d), Is.True);
        Assert.That(calm.MustLook((1, 0, 3), true, 0.1d), Is.True);
        Assert.That(calm.WasSafetyLook, Is.False);
    }

    [Test]
    public void MustLook_AsLongAsSomethingWaits()
    {
        SceneCalm calm = Settled();
        calm.News();
        calm.MustLook(Here, false, 0.1d);
        calm.Looked(false);
        Assert.That(calm.MustLook(Here, false, 0.13d), Is.True);
        calm.Looked(true);
        Assert.That(calm.MustLook(Here, false, 0.16d), Is.False);
    }

    // news that comes while the game looks must not be lost
    [Test]
    public void News_DuringTheLook()
    {
        SceneCalm calm = Settled();
        calm.News();
        calm.MustLook(Here, false, 0.1d);
        calm.News();
        calm.Looked(true);
        Assert.That(calm.MustLook(Here, false, 0.13d), Is.True);
    }

    [TestCase(0.5d)]
    [TestCase(2d)]
    public void Slide_ARunnerMovesEvenly(double every)
    {
        const float speed = 7f;
        var slide = new MarkerSlide();
        float before = 0f;
        for (int i = 0; i <= 1000; i++)
        {
            double now = i * 0.01d;
            if (i % (int)(every * 100d) == 0)
            {
                slide.Heard((float)(speed * now), 0f, now);
            }

            float at = slide.At(now).East;
            if (now > 3d * every)
            {
                Assert.That(at - before, Is.EqualTo(speed * 0.01f).Within(0.01f));
                Assert.That(speed * now - at, Is.LessThanOrEqualTo(speed * every * 1.3d + 0.1d));
            }

            before = at;
        }
    }

    [Test]
    public void Slide_UnevenMessages_TheMarkerNeverStops()
    {
        const float speed = 7f;
        var slide = new MarkerSlide();
        float before = 0f;
        double next = 0d;
        for (int i = 0; i <= 2000; i++)
        {
            double now = i * 0.01d;
            if (now >= next)
            {
                slide.Heard((float)(speed * now), 0f, now);
                next += next % 1d < 0.3d ? 0.45d : 0.55d;
            }

            float at = slide.At(now).East;
            if (now > 3d)
            {
                Assert.That(at - before, Is.GreaterThan(speed * 0.005f), $"at {now:0.00}s");
            }

            before = at;
        }
    }

    [Test]
    public void Slide_ATeleportIsAJump()
    {
        var slide = new MarkerSlide();
        slide.Heard(0f, 0f, 0d);
        slide.Heard(5000f, 0f, 0.5d);
        Assert.That(slide.At(0.5d).East, Is.EqualTo(5000f));
    }
}
