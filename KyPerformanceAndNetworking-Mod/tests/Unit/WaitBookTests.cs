// WaitBookTests.cs - unit tests: what waits is created by kind and place (STR-01, STR-30).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class WaitBookTests
{
    private const int Animal = 0;
    private const int Solid = 2;
    private const int Ground = 3;

    private readonly List<int> _taken = new();
    private WaitBook<int> _book;
    private ViewOrder _order;

    [SetUp]
    public void SetUp()
    {
        _taken.Clear();
        _book = new WaitBook<int>();
        _order = new ViewOrder();
        _order.Look((8f, 8f), false, (0f, 1f), 1d);
    }

    [Test]
    public void FirstRing_IsTheNearestOfAllKinds()
    {
        Assert.That(_book.FirstRing(_order), Is.EqualTo(int.MaxValue));
        _book.Put(Solid, (0, 7), 1);
        _book.Put(Animal, (0, -4), 2);
        Assert.That(_book.FirstRing(_order), Is.EqualTo(3));
    }

    [Test]
    public void Each_LooksAtEverything_AndTakesNothing()
    {
        _book.Put(Solid, (0, 7), 1);
        _book.Put(Animal, (0, -4), 2);
        _book.Each(_taken.Add);
        Assert.That(_taken, Is.EquivalentTo(new[] { 1, 2 }));
        Assert.That(_book.Count, Is.EqualTo(2));
    }

    [Test]
    public void Take_TheGroundFirst_ThenTheNearest()
    {
        _book.Put(Solid, (0, 4), 10);
        _book.Put(Solid, (0, 0), 20);
        _book.Put(Ground, (0, 9), 30);

        Assert.That(Take(10), Is.EqualTo(3));
        Assert.That(_taken, Is.EqualTo(new[] { 30, 20, 10 }));
        Assert.That(_book.Count, Is.Zero);
        Assert.That(_book.TakenFrom, Is.Zero, "one of them was right beside the player");
    }

    [Test]
    public void Take_WhenThePlayerTurns_TheOtherSideComesFirst()
    {
        foreach (int item in Enumerable.Range(0, 10))
        {
            _book.Put(Solid, (0, 8), 100 + item);
            _book.Put(Solid, (0, -8), 200 + item);
        }

        Take(5);
        Assert.That(_taken, Is.All.InRange(100, 109));
        _taken.Clear();
        _order.Look((8f, 8f), false, (0f, -1f), 2d);
        Take(10);
        Assert.That(_taken, Is.All.InRange(200, 209));
    }

    [Test]
    public void Take_OnlyAPart_TheFirstOnesOfTheCell_AndNothingIsLost()
    {
        foreach (int item in Enumerable.Range(0, 100).Reverse())
        {
            _book.Put(Solid, (2, 0), item);
        }

        Assert.That(Take(5), Is.EqualTo(5));
        Assert.That(_taken, Is.EquivalentTo(new[] { 0, 1, 2, 3, 4 }));
        Assert.That(_book.Count, Is.EqualTo(95));
        Assert.That(Take(1000), Is.EqualTo(95));
        Assert.That(_taken.Distinct().Count(), Is.EqualTo(100));
    }

    [Test]
    public void Lift_TakesTheWantedOnesOfAllCells_AndNothingElse()
    {
        _book.Put(Solid, (0, 0), 1);
        _book.Put(Solid, (0, 5), 2);
        _book.Put(Solid, (0, 5), 3);

        Assert.That(_book.Lift(item => item != 3, _taken), Is.EqualTo(2));
        Assert.That(_taken, Is.EquivalentTo(new[] { 1, 2 }));
        Assert.That(_book.Count, Is.EqualTo(1));
        Assert.That(_book.FirstRing(_order), Is.EqualTo(4), "the empty cell beside the player counts no more");
        _taken.Clear();
        Assert.That(Take(10), Is.EqualTo(1));
        Assert.That(_taken, Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Clear_NothingWaits()
    {
        _book.Put(1, (1, 1), 1);
        _book.Clear();

        Assert.That(_book.Count, Is.Zero);
        Assert.That(Take(1), Is.Zero);
    }

    private int Take(int most)
    {
        return _book.Take(most, _order, (one, other) => one.CompareTo(other), _taken);
    }
}
