// WaitBookTests.cs - unit tests: what waits is created by kind and distance (STR-01).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WaitBookTests
{
    private readonly List<int> _taken = new();
    private WaitBook<int> _book;

    [SetUp]
    public void SetUp()
    {
        _taken.Clear();
        _book = new WaitBook<int>();
    }

    [Test]
    public void FirstRing_IsTheNearestOfAllKinds()
    {
        Assert.That(_book.FirstRing(), Is.EqualTo(int.MaxValue));
        _book.Put(900, 6, 1);
        _book.Put(10, 3, 2);
        Assert.That(_book.FirstRing(), Is.EqualTo(3));
    }

    [Test]
    public void Take_TheHigherKindFirst_ThenTheNearest()
    {
        _book.Put(0, 1, 10);
        _book.Put(0, 0, 20);
        _book.Put(3, 5, 30);

        Assert.That(_book.Take(10, (one, other) => one.CompareTo(other), _taken), Is.EqualTo(3));
        Assert.That(_taken, Is.EqualTo(new[] { 30, 20, 10 }));
        Assert.That(_book.Count, Is.Zero);
    }

    [Test]
    public void Take_OnlyAPart_TheFirstOnesOfTheRing()
    {
        foreach (int item in Enumerable.Range(0, 100).Reverse())
        {
            _book.Put(0, 2, item);
        }

        Assert.That(_book.Take(5, (one, other) => one.CompareTo(other), _taken), Is.EqualTo(5));
        Assert.That(_taken, Is.EquivalentTo(new[] { 0, 1, 2, 3, 4 }));
        Assert.That(_book.Count, Is.EqualTo(95));
        Assert.That(_book.Take(1000, (one, other) => one.CompareTo(other), _taken), Is.EqualTo(95));
        Assert.That(_taken.Distinct().Count(), Is.EqualTo(100));
    }

    [Test]
    public void Clear_NothingWaits()
    {
        _book.Put(1, 1, 1);
        _book.Clear();

        Assert.That(_book.Count, Is.Zero);
        Assert.That(_book.Take(1, (one, other) => one.CompareTo(other), _taken), Is.Zero);
    }
}
