// ThreadNotesTests.cs - unit tests: log lines of other threads wait for the main thread.

using System.Linq;
using System.Threading.Tasks;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

[NonParallelizable]
public class ThreadNotesTests
{
    [TearDown]
    public void LogOnAgain()
    {
        Empty();
        DebugLogOn.Connect();
    }

    [SetUp]
    public void Empty()
    {
        RuleLog.Connect(null, null);
        while (ThreadNotes.TryTake(out _))
        {
            // what another test left
        }
    }

    [Test]
    public void Verbose_WaitsOnlyWhileTheDebugLogIsOn()
    {
        ThreadNotes.Verbose("off");
        Assert.That(ThreadNotes.TryTake(out _), Is.False);

        int written = 0;
        RuleLog.Connect(_ => written++, () => true);
        ThreadNotes.Verbose("on");
        Assert.That(written, Is.Zero, "nothing is written on the thread that says it");
        Assert.That(ThreadNotes.TryTake(out (bool Warns, string Line) note), Is.True);
        Assert.That(note, Is.EqualTo((false, "on")));
    }

    [Test]
    public void Warn_WaitsAlways()
    {
        ThreadNotes.Warn("fault");
        Assert.That(ThreadNotes.TryTake(out (bool Warns, string Line) note), Is.True);
        Assert.That(note, Is.EqualTo((true, "fault")));
        Assert.That(ThreadNotes.TryTake(out _), Is.False);
    }

    [Test]
    public void FullList_KeepsTheFirstLines()
    {
        foreach (int i in Enumerable.Range(0, ThreadNotes.Most + 5))
        {
            ThreadNotes.Warn($"{i}");
        }

        int count = 0;
        while (ThreadNotes.TryTake(out (bool Warns, string Line) note))
        {
            Assert.That(note.Line, Is.EqualTo($"{count}"));
            count++;
        }

        Assert.That(count, Is.EqualTo(ThreadNotes.Most));
    }

    [Test]
    public void ManyThreads_NothingIsLost()
    {
        Parallel.For(0, ThreadNotes.Most / 2, i => ThreadNotes.Warn($"{i}"));
        int count = 0;
        while (ThreadNotes.TryTake(out _))
        {
            count++;
        }

        Assert.That(count, Is.EqualTo(ThreadNotes.Most / 2));
    }
}
