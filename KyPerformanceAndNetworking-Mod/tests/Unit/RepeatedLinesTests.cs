// RepeatedLinesTests.cs - unit tests: the same fault is written once and counted, another one is new (FND-18).

using System.Linq;
using System.Threading.Tasks;
using KyPerformanceAndNetworking.Features.LogLines.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RepeatedLinesTests
{
    private const string Fault = "NullReferenceException: no object\nStack trace:\nPiece.Awake ()\nZNetScene.Add ()";
    private RepeatedLines _lines;

    [SetUp]
    public void Begin()
    {
        _lines = new RepeatedLines();
    }

    [Test]
    public void IsNew_TheFirstOneOnly_AndTheRestIsCounted()
    {
        bool[] answers = Enumerable.Range(0, 2488)
            .Select(i => Ask($"12/28/2026 14:32:{i}: Ran out of virtual channels ({i})")).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(answers.Count(isNew => isNew), Is.EqualTo(1));
            Assert.That(answers[0], Is.True);
            Assert.That(_lines.TakeNews(), Is.EqualTo(new[]
                { (2487, "[Warning: Unity Log] 12/28/2026 14:32:0: Ran out of virtual channels (0)") }));
            Assert.That(_lines.TakeNews(), Is.Empty, "told once");
        }
    }

    [TestCase("Ran out of virtual voices", "Unity Log", "Warning", Description = "another text")]
    [TestCase("Ran out of virtual channels", "Other Mod", "Warning", Description = "another mod")]
    [TestCase("Ran out of virtual channels", "Unity Log", "Error", Description = "another level")]
    public void IsNew_AnythingElseIsWritten(string text, string source, string level)
    {
        Ask("Ran out of virtual channels");
        Assert.That(_lines.IsNew(new object(), source, level, text), Is.True);
    }

    [Test]
    public void IsNew_TheSameErrorInAnotherMethodIsAnotherFault()
    {
        Ask(Fault);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Ask(Fault.Replace("Piece.Awake", "Door.Awake")), Is.True, "another method on top");
            Assert.That(Ask(Fault.Replace("ZNetScene.Add", "ZNetScene.Spawn")), Is.False, "called from elsewhere");
        }
    }

    [Test]
    public void IsNew_BothWritersGetTheSameAnswerAndItCountsOnce()
    {
        var first = new object();
        var again = new object();
        bool[] answers = { Ask("fault", first), Ask("fault", first), Ask("fault", again), Ask("fault", again) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(answers, Is.EqualTo(new[] { true, true, false, false }));
            Assert.That(_lines.TakeNews().Single().Count, Is.EqualTo(1));
        }
    }

    [Test]
    public void IsNew_WithTooManyKindsEverythingNewIsWritten()
    {
        // letters, because numbers do not make a difference
        for (int i = 0; i < RepeatedLines.MostKinds; i++)
        {
            Ask(new string('a', i + 1));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Ask("one more"), Is.True);
            Assert.That(Ask("one more"), Is.True, "nobody keeps it in mind");
            Assert.That(Ask("aaa"), Is.False);
        }
    }

    [Test]
    public void IsNew_FromManyThreads_LosesNone()
    {
        int written = 0;
        Parallel.For(0, 4000, _ =>
        {
            if (Ask("fault"))
            {
                System.Threading.Interlocked.Increment(ref written);
            }
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(written, Is.EqualTo(1));
            Assert.That(_lines.TakeNews().Single().Count, Is.EqualTo(3999));
        }
    }

    [Test]
    public void Forget_EverythingIsNewAgain()
    {
        Ask("fault");
        _lines.Forget();
        Assert.That(Ask("fault"), Is.True);
    }

    [TestCase(null, "")]
    [TestCase("no number", "no number")]
    [TestCase("12 of 345", "# of #")]
    [TestCase("a\nStack trace:\nOnly.One ()", "a|Only.One ()")]
    public void KeyOf_WithoutNumbers(string text, string expected)
    {
        Assert.That(RepeatedLines.KeyOf(text ?? string.Empty), Is.EqualTo(expected));
    }

    private bool Ask(string text, object line = null)
    {
        return _lines.IsNew(line ?? new object(), "Unity Log", "Warning", text);
    }
}
