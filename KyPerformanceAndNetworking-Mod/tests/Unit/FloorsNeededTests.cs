// FloorsNeededTests.cs - unit tests: only the floors under the animals come before their turn (STR-29).

using System.Linq;
using KyPerformanceAndNetworking.Features.Loading.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FloorsNeededTests
{
    [TestCase(0f, 0f)]
    [TestCase(-7.4f, 100.9f)]
    [TestCase(2.99f, -3.01f)]
    public void EveryFloorThatCanReachUnderIt_AndNotTheWholeBase(float east, float north)
    {
        var floors = new FloorsNeeded();
        floors.Add(east, north);
        foreach (float x in Enumerable.Range(-12, 25).Select(half => half / 2f))
        {
            foreach (float y in Enumerable.Range(-12, 25).Select(half => half / 2f))
            {
                Assert.That(floors.Needs(east + x, north + y), Is.True, $"{x}, {y} beside it");
            }
        }

        Assert.That(floors.Needs(east + 10f, north), Is.False);
        Assert.That(floors.Needs(east, north - 10f), Is.False);
        floors.Clear();
        Assert.That(floors.Needs(east, north), Is.False);
    }
}
