// SailMemoryTests.cs - unit tests: when the cloth of a sail is set up again (EXT-03).

using KyPerformanceAndNetworking.Features.Movement.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SailMemoryTests
{
    [Test]
    public void AMovingSail_IsSetUpInEveryStep()
    {
        var sail = new SailMemory();
        for (int step = 0; step < 50; step++)
        {
            Assert.That(sail.MustSet(step * 0.02f, step * 0.02d), Is.True);
        }
    }

    [Test]
    public void AStillSail_OnceASecond()
    {
        var sail = new SailMemory();
        int set = 0;
        for (int step = 0; step < 500; step++)
        {
            set += sail.MustSet(0f, step * 0.02d) ? 1 : 0;
        }

        Assert.That(set, Is.InRange(9, 11));
    }
}
