// SendOrderTests.cs - unit tests: the best come first, every kind gets its share, and nothing is lost (NET-05).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Networking.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class SendOrderTests
{
    [Test]
    public void NearestFew_KeepsTheSameAsAFullSort()
    {
        var random = new Random(2);
        for (int round = 0; round < 200; round++)
        {
            int count = random.Next(0, 300);
            var few = new NearestFew<int>(20);
            float[] values = Enumerable.Range(0, count).Select(_ => (float)random.Next(0, 50)).ToArray();
            var dropped = new List<int>();
            for (int i = 0; i < count; i++)
            {
                if (few.Add(i, values[i], out int gone))
                {
                    dropped.Add(gone);
                }
            }

            var kept = new Queue<int>();
            few.MoveTo(kept);
            Assert.That(kept, Is.EqualTo(Enumerable.Range(0, count).OrderBy(i => values[i]).ThenBy(i => i).Take(20)));
            Assert.That(kept.Concat(dropped), Is.EquivalentTo(Enumerable.Range(0, count)));
            Assert.That(few.Count, Is.Zero);
        }
    }

    [Test]
    public void MoveTo_LosesNothing_AndUsesEveryShare()
    {
        var order = new SendOrder<string>();
        var all = new List<string>();
        foreach (SendClass kind in Enum.GetValues(typeof(SendClass)))
        {
            for (int i = 0; i < 1000; i++)
            {
                string name = $"{kind}{i}";
                all.Add(name);
                order.Add(name, kind, i);
            }
        }

        var result = new List<string> { "old" };
        order.MoveTo(result, false);
        Assert.That(result, Is.EquivalentTo(all));
        List<string> first = result.Take(245).ToList();
        Assert.That(first.Count(name => name.StartsWith("Fight")), Is.EqualTo(56));
        Assert.That(first.Count(name => name.StartsWith("Actor")), Is.EqualTo(42));
        Assert.That(first.Count(name => name.StartsWith("World")), Is.EqualTo(14));
        Assert.That(first.Count(name => name.StartsWith("Scenery")), Is.EqualTo(7));
        Assert.That(first.Count(name => name.StartsWith("Late")), Is.EqualTo(35));
        Assert.That(first[0], Is.EqualTo("Urgent0"));
        Assert.That(first.Where(name => name.StartsWith("Scenery")), Is.EqualTo(
            Enumerable.Range(0, 7).Select(i => $"Scenery{i}")));
    }

    [Test]
    public void MoveTo_WhileLoading_GroundAndPiecesGetTheMost()
    {
        var order = new SendOrder<SendClass>();
        for (int i = 0; i < 100; i++)
        {
            order.Add(SendClass.Actor, SendClass.Actor, i);
            order.Add(SendClass.World, SendClass.World, i);
        }

        var result = new List<SendClass>();
        order.MoveTo(result, true);
        Assert.That(result.Take(26).Count(kind => kind == SendClass.World), Is.EqualTo(24));
    }

    [TestCase("Actor", true, 0.9f, "Actor")]
    [TestCase("Actor", true, 1.1f, "Late")]
    [TestCase("Scenery", true, 19f, "Scenery")]
    [TestCase("Scenery", false, 99f, "Scenery")]
    [TestCase("Urgent", true, 99f, "Urgent")]
    public void Limits_BringWhatWaitedTooLongToTheFront(string kind, bool known, float waited, string now)
    {
        var before = (SendClass)Enum.Parse(typeof(SendClass), kind);
        Assert.That(SendLimits.Of(before, known, waited).ToString(), Is.EqualTo(now));
    }

    [Test]
    public void MoveTo_OneKindOnly_GetsEverything_InOrder()
    {
        var order = new SendOrder<int>();
        order.Add(3, SendClass.Scenery, 3f);
        order.Add(1, SendClass.Scenery, 1f);
        order.Add(2, SendClass.Scenery, 2f);
        var result = new List<int>();
        order.MoveTo(result, false);
        Assert.That(result, Is.EqualTo(new[] { 1, 2, 3 }));
        order.MoveTo(result, false);
        Assert.That(result, Is.Empty);
    }
}
