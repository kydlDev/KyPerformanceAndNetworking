// SettleNotesTests.cs - unit tests: only a value that stands still is stored (NET-42).

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SettleNotesTests
{
    private readonly List<(int Thing, float Value)> _stored = new();
    private SettleNotes<int> _notes;

    [SetUp]
    public void Begin()
    {
        _stored.Clear();
        _notes = new SettleNotes<int>();
    }

    [Test]
    public void Round_OnlyTheLastValueIsStored_AfterTheWait()
    {
        _notes.Note(1, 100f, 0d);
        _notes.Note(1, 80f, 5d);
        _notes.Note(1, 60f, 10d);
        _notes.Round(100, 25d, Store);
        Assert.That(_stored, Is.Empty);
        _notes.Round(100, 30d, Store);
        Assert.That(_stored, Is.EqualTo(new[] { (1, 60f) }));
        Assert.That(_notes.Count, Is.Zero);
    }

    [Test]
    public void Round_LooksAtNoMoreThanItMay_AndComesToAll()
    {
        for (int i = 0; i < 10; i++)
        {
            _notes.Note(i, i, 0d);
        }

        Assert.That(_notes.Round(4, 60d, Store), Is.EqualTo(4));
        Assert.That(_stored, Has.Count.EqualTo(4));
        _notes.Round(4, 60d, Store);
        _notes.Round(4, 60d, Store);
        Assert.That(_stored, Has.Count.EqualTo(10));
    }

    [Test]
    public void Finish_NothingIsLost()
    {
        _notes.Note(1, 10f, 0d);
        _notes.Note(2, 20f, 0d);
        _notes.Finish(Store);
        Assert.That(_stored, Is.EquivalentTo(new[] { (1, 10f), (2, 20f) }));
        Assert.That(_notes.Count, Is.Zero);
    }

    private void Store(int thing, float value)
    {
        _stored.Add((thing, value));
    }
}
