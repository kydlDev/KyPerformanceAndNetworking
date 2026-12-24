// ChangeGridTests.cs - unit tests: something new is noticed by everything it can touch (FND-01, SIM-01, SIM-03).

using System;
using KyPerformanceAndNetworking.Features.Buildings.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ChangeGridTests
{
    [Test]
    public void Added_IsSeenEverywhereWithinReach()
    {
        var random = new Random(3);
        for (int i = 0; i < 2000; i++)
        {
            var grid = new ChangeGrid();
            float east = (float)(random.NextDouble() * 400d - 200d);
            float north = (float)(random.NextDouble() * 400d - 200d);
            float dx = (float)(random.NextDouble() * 2d - 1d) * ChangeGrid.Reach;
            float dz = (float)(random.NextDouble() * 2d - 1d) * ChangeGrid.Reach;
            int before = grid.NumberAt(east + dx, north + dz);
            grid.Added(east, north);
            Assert.That(grid.NumberAt(east + dx, north + dz), Is.GreaterThan(before));
        }
    }

    [Test]
    public void Added_FarAwayChangesNothing()
    {
        var grid = new ChangeGrid();
        grid.Added(0f, 0f);
        int before = grid.NumberAt(0f, 0f);
        grid.Added(ChangeGrid.Reach + 2f * ChangeGrid.Side, 0f);
        Assert.That(grid.NumberAt(0f, 0f), Is.EqualTo(before));
    }

    [Test]
    public void NumberAt_NeverComesBack()
    {
        var grid = new ChangeGrid();
        grid.Added(0f, 0f);
        int first = grid.NumberAt(0f, 0f);
        grid.Added(100f, 0f);
        grid.Added(0f, 0f);
        Assert.That(grid.NumberAt(0f, 0f), Is.GreaterThan(first));
    }
}
