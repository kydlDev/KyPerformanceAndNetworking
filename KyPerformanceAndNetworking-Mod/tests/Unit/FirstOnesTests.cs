// FirstOnesTests.cs - unit tests: the first ones are the right ones, and nothing is lost (STR-02).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FirstOnesTests
{
    [TestCase(1, 50, 1000000, 3)]
    [TestCase(30000, 2000, 1000000, 1)]
    [TestCase(30000, 2000, 5, 2, Description = "nearly all are equal")]
    [TestCase(4001, 2000, 1, 4, Description = "all are equal")]
    [TestCase(100, 2000, 1000, 5, Description = "a short list is sorted as in the game")]
    [TestCase(0, 2000, 1, 6)]
    public void Sort_TheFirstOnesAreRight(int count, int few, int different, int seed)
    {
        var random = new Random(seed);
        var all = Enumerable.Range(0, count).Select(_ => random.Next(different)).ToList();
        List<int> right = all.OrderBy(number => number).ToList();

        FirstOnes.Sort(all, few, (a, b) => a.CompareTo(b));

        Assert.That(all.Take(few), Is.EqualTo(right.Take(few)));
        Assert.That(all.OrderBy(number => number), Is.EqualTo(right));
    }
}
