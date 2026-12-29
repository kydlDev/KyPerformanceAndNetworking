// MemoryTests.cs - unit tests: unchanged looks and figures are left out, changed ones never (SIM-04, 21, 22).

using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class MemoryTests
{
    [Test]
    public void APieceThatIsGone_IsForgotten()
    {
        var looks = new LookMemory();
        looks.IsNew(7, 1f, 0f);
        looks.Drop(7);
        Assert.That(looks.Count, Is.Zero);
        Assert.That(looks.IsNew(7, 1f, 0f), Is.True);
    }

    [Test]
    public void Look_IsSetAgainOnlyWhenHealthOrSnowChanged()
    {
        var looks = new LookMemory();
        Assert.That(looks.IsNew(1, 1f, 0f), Is.True);
        Assert.That(looks.IsNew(1, 1f, 0f), Is.False);
        Assert.That(looks.IsNew(1, 0.7f, 0f), Is.True);
        Assert.That(looks.IsNew(1, 0.7f, 0.3f), Is.True);
        Assert.That(looks.IsNew(1, 0.7f, 0.3f), Is.False);
        Assert.That(looks.IsNew(2, 0.7f, 0.3f), Is.True);
        Assert.That(looks.Count, Is.EqualTo(2));
        looks.Clear();
        Assert.That(looks.IsNew(1, 0.7f, 0.3f), Is.True);
    }

    [Test]
    public void Refresh_AChangeIsNeverLeftOut()
    {
        var memory = new RefreshMemory(1d, 0d);
        for (uint revision = 0; revision < 100; revision++)
        {
            Assert.That(memory.IsDue(16, revision, 0.001d * revision), Is.True);
        }
    }

    [Test]
    public void Refresh_UnchangedIsLeftOutUntilTheFullRefresh()
    {
        var memory = new RefreshMemory(1d, 0d);
        Assert.That(memory.IsDue(16, 7, 0d), Is.True);
        Assert.That(memory.IsDue(16, 7, 0.5d), Is.False);
        Assert.That(memory.IsDue(16, 7, 1d), Is.True);
        Assert.That(memory.IsDue(16, 7, 1.5d), Is.False);
    }

    [Test]
    public void Refresh_GoesOnWhileValuesGlide()
    {
        var memory = new RefreshMemory(10d, 1.5d);
        memory.IsDue(16, 7, 0d);
        Assert.That(memory.IsDue(16, 7, 1d), Is.True);
        Assert.That(memory.IsDue(16, 7, 1.4d), Is.True);
        Assert.That(memory.IsDue(16, 7, 1.6d), Is.False);
    }

    [Test]
    public void Refresh_TheFirstFullRefreshIsSpread()
    {
        var memory = new RefreshMemory(1d, 0d);
        memory.IsDue(16, 7, 0d);
        memory.IsDue(24, 7, 0d);
        Assert.That(memory.IsDue(16, 7, 1.2d), Is.True);
        Assert.That(memory.IsDue(24, 7, 1.2d), Is.False);
        Assert.That(memory.IsDue(24, 7, 1.5d), Is.True);
        memory.Clear();
        Assert.That(memory.Count, Is.Zero);
    }

    [Test]
    public void Counter_CountsAndStartsAgain()
    {
        var counter = new WorkCounter();
        counter.Count(true);
        counter.Count(false);
        counter.Count(false);
        Assert.That(counter.IsIdle, Is.False);
        Assert.That(counter.TakeText(), Is.EqualTo("1 done, 2 skipped"));
        Assert.That(counter.IsIdle, Is.True);
        counter.Count(false);
        Assert.That(counter.IsIdle, Is.False, "what could be left out counts too");
        Assert.That(counter.TakeText(), Is.EqualTo("0 done, 1 skipped"));
        Assert.That(counter.TakeText(), Is.EqualTo("0 done, 0 skipped"));
    }
}
