// ReflectionAndSignTests.cs - unit tests of when reflections are drawn and signs show their text (REN-12, REN-14).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ReflectionAndSignTests
{
    [TestCase(5f, 1f)]
    [TestCase(10f, 1f)]
    [TestCase(14f, 0.5f)]
    [TestCase(18f, 0f)]
    [TestCase(80f, 0f)]
    public void PlantLight_FadesAndIsOffFarAway(float distance, float share)
    {
        Assert.That(PlantLightReach.Share(distance), Is.EqualTo(share).Within(0.001f));
    }

    [TestCase(103d, 0f, "Clear", false, TestName = "nothing changed")]
    [TestCase(103d, 1f, "Clear", false, TestName = "one step")]
    [TestCase(103d, 2f, "Clear", true, TestName = "a few steps")]
    [TestCase(103d, 0f, "Rain", true, TestName = "other weather")]
    [TestCase(109d, 0f, "Clear", true, TestName = "after nine seconds")]
    [TestCase(50d, 0f, "Clear", true, TestName = "another world began")]
    public void IsDue_WhenThePictureIsNoLongerRight(double now, float moved, string weather, bool expected)
    {
        var need = new ReflectionNeed();
        Assert.That(need.IsDue(100d, (5f, 5f, 5f), "Clear"), Is.True, "there is no picture yet");
        need.Taken(100d, (5f, 5f, 5f), "Clear");
        Assert.That(need.IsDue(now, (5f + moved, 5f, 5f), weather), Is.EqualTo(expected));
        need.Clear();
        Assert.That(need.IsDue(now, (5f, 5f, 5f), "Clear"), Is.True);
    }

    [TestCase(false, 44f, false)]
    [TestCase(false, 46f, true)]
    [TestCase(true, 42f, true)]
    [TestCase(true, 39f, false)]
    public void SignText_DoesNotBlinkAtTheBorder(bool isGone, float distance, bool expected)
    {
        Assert.That(SignReach.MayGo(isGone, distance), Is.EqualTo(expected));
    }
}
