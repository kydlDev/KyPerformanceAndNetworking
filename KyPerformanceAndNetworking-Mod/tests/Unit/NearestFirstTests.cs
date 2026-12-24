// NearestFirstTests.cs - unit tests: the first sensed enemy by distance is the one the game would choose (SIM-09).

using System;
using KyPerformanceAndNetworking.Features.Creatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class NearestFirstTests
{
    [Test]
    public void Take_FromNearToFar_ThenNull()
    {
        var search = new NearestFirst<string>();
        search.Add("far", 30f);
        search.Add("near", 1f);
        search.Add("middle", 10f);
        Assert.That(new[] { search.Take(), search.Take(), search.Take(), search.Take() },
            Is.EqualTo(new[] { "near", "middle", "far", null }));
    }

    [Test]
    public void Clear_StartsAgain()
    {
        var search = new NearestFirst<string>();
        search.Add("old", 1f);
        search.Clear();
        Assert.That(search.Count, Is.Zero);
        Assert.That(search.Take(), Is.Null);
    }

    [Test]
    public void Search_ChoosesTheSameAsTheGame()
    {
        var random = new Random(5);
        var search = new NearestFirst<string>();
        for (int round = 0; round < 500; round++)
        {
            int count = random.Next(0, 200);
            string expected = null;
            float best = 99999f;
            search.Clear();
            for (int i = 0; i < count; i++)
            {
                // few different distances, so ties happen often; a name that starts with + is sensed
                float distance = random.Next(0, 40);
                string name = (random.Next(4) == 0 ? "+" : "-") + i;
                search.Add(name, distance);
                if (name[0] == '+' && (distance < best || expected == null))
                {
                    expected = name;
                    best = distance;
                }
            }

            string found = search.Take();
            while (found != null && found[0] != '+')
            {
                found = search.Take();
            }

            Assert.That(found, Is.EqualTo(expected));
        }
    }
}
