// SnowNotesTests.cs - unit tests: settling snow is told in few steps, and none of it is lost (BIO-01).

using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SnowNotesTests
{
    // the game's own numbers at 60 frames a second: a tenth of a frame's time, once a second
    [Test]
    public void AWholeSnowfall_FewSteps_SameEnd()
    {
        var notes = new SnowNotes<int>();
        float stored = 0f;
        int told = 0;
        int visits = 0;
        float amount = 0f;
        while (amount < SnowNotes<int>.Full)
        {
            float before = amount;
            amount = notes.Read(1, stored) + 0.1f / 60f;
            Assert.That(amount, Is.GreaterThan(before));
            Assert.That(amount - stored, Is.LessThan(SnowNotes<int>.Step + 0.002f), "others see nearly the same");
            if (notes.MustStore(1, stored, amount))
            {
                stored = amount;
                told++;
            }

            visits++;
        }

        Assert.That(stored, Is.GreaterThanOrEqualTo(SnowNotes<int>.Full), "the end is always told");
        Assert.That(visits, Is.InRange(590, 610));
        Assert.That(told, Is.LessThan(60));
    }

    [Test]
    public void SomebodyShovelsIt_TheirAmountCounts()
    {
        var notes = new SnowNotes<int>();
        Assert.That(notes.MustStore(1, 0.5f, 0.51f), Is.False);
        Assert.That(notes.Read(1, 0.5f), Is.EqualTo(0.51f));
        Assert.That(notes.Read(1, 0.2f), Is.EqualTo(0.2f), "stored by somebody else in between");
        Assert.That(notes.MustStore(1, 0.5f, 0.3f), Is.True, "less snow is told at once");
        Assert.That(notes.Count, Is.Zero);
    }
}
