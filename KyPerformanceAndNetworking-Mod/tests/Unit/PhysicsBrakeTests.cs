// PhysicsBrakeTests.cs - unit tests: the brake needs several slow frames, and a longer good time to go off (SIM-25).

using KyPerformanceAndNetworking.Features.SlowFrames.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class PhysicsBrakeTests
{
    private const double Slow = PhysicsBrake.LongFrameMs + 1d;
    private const double Good = PhysicsBrake.LongFrameMs;

    [Test]
    public void OneHitch_DoesNothing()
    {
        var brake = new PhysicsBrake();
        Repeat(brake, Slow, PhysicsBrake.LongFrames - 1);
        Assert.That(brake.Frame(Good, true), Is.False);
        Assert.That(brake.Frame(Slow, true), Is.False);
    }

    [Test]
    public void ComesOnAfterSlowFrames_AndStaysUntilItWasGoodForLong()
    {
        PhysicsBrake brake = Braking();
        Repeat(brake, Good, PhysicsBrake.GoodFrames - 1);
        Assert.That(brake.IsOn, Is.True);
        brake.Frame(Slow, true);
        Repeat(brake, Good, PhysicsBrake.GoodFrames - 1);
        Assert.That(brake.IsOn, Is.True);
        Assert.That(brake.Frame(Good, true), Is.False);
    }

    [Test]
    public void NotAllowed_IsOffAtOnce()
    {
        Assert.That(Braking().Frame(Slow, false), Is.False);
        PhysicsBrake brake = Braking();
        brake.Clear();
        Assert.That(brake.IsOn, Is.False);
    }

    private static PhysicsBrake Braking()
    {
        var brake = new PhysicsBrake();
        Repeat(brake, Slow, PhysicsBrake.LongFrames);
        Assert.That(brake.IsOn, Is.True);
        return brake;
    }

    private static void Repeat(PhysicsBrake brake, double frameMs, int times)
    {
        for (int i = 0; i < times; i++)
        {
            brake.Frame(frameMs, true);
        }
    }
}
