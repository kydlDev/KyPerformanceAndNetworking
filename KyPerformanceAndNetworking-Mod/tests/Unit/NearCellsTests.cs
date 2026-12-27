// NearCellsTests.cs - unit tests: only the nearest cells are opened, and nothing is lost (NET-28).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class NearCellsTests
{
    private readonly HashSet<int> _gone = new();
    private readonly List<int> _into = new();
    private NearCells<int> _cells;
    private int _looks;

    [SetUp]
    public void Begin()
    {
        _gone.Clear();
        _into.Clear();
        _looks = 0;
        _cells = new NearCells<int>(EqualityComparer<int>.Default);
        for (int i = 0; i < 10000; i++)
        {
            _cells.Add(i, (i / 100, 0), false);
        }
    }

    [Test]
    public void Collect_OpensOnlyTheNearestCells()
    {
        Assert.That(_cells.Collect(250, Ring, Owed, _into), Is.True);
        Assert.That(_into, Is.EquivalentTo(Enumerable.Range(0, 300)));
        Assert.That(_looks, Is.LessThan(1000));
    }

    [Test]
    public void Collect_WhatWentOutIsForgotten()
    {
        _gone.UnionWith(Enumerable.Range(0, 200));
        _cells.Collect(100, Ring, Owed, _into);
        Assert.That(_into, Is.EquivalentTo(Enumerable.Range(200, 100)));
        Assert.That(_cells.Count, Is.EqualTo(9800));
    }

    [Test]
    public void Collect_WhatCannotWaitComesFromAnyDistance()
    {
        _cells.Add(-1, (99, 0), true);
        _cells.Collect(100, Ring, Owed, _into);
        Assert.That(_into, Does.Contain(-1));
    }

    [Test]
    public void Collect_TheLastOnesSayThatNothingIsLeft()
    {
        Assert.That(_cells.Collect(100000, Ring, Owed, _into), Is.False);
        Assert.That(_into, Has.Count.EqualTo(10000));
    }

    private static int Ring((int East, int North) cell)
    {
        return cell.East;
    }

    private bool Owed(int record)
    {
        _looks++;
        return !_gone.Contains(record);
    }
}
