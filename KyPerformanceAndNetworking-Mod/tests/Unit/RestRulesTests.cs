// RestRulesTests.cs - unit tests: which animals rest, and that none is left out for long (SIM-06b).

using System.Linq;
using KyPerformanceAndNetworking.Features.Creatures.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RestRulesTests
{
    [TestCase(20, 3f, false, true, TestName = "AStillAnimalOfAHerd_Rests")]
    [TestCase(19, 60f, false, false, TestName = "WithoutAHerd_NothingRests")]
    [TestCase(80, 2.9f, false, false, TestName = "AnAnimalThatJustStopped_IsAwake")]
    [TestCase(80, 60f, true, false, TestName = "WithAPlayerNear_EveryAnimalIsAwake")]
    public void MayRest_Cases(int creatures, float still, bool near, bool expected)
    {
        Assert.That(RestRules.MayRest(creatures, still, near), Is.EqualTo(expected));
    }

    [TestCase(0)]
    [TestCase(7)]
    [TestCase(-40123)]
    [TestCase(int.MaxValue)]
    public void EveryAnimal_HasItsTurn_InEveryFourthStep(int number)
    {
        int[] turns = Enumerable.Range(0, 40).Where(step => RestRules.IsTurn(step, number)).ToArray();
        Assert.That(turns, Has.Length.EqualTo(10));
        Assert.That(turns.Zip(turns.Skip(1), (one, next) => next - one), Is.All.EqualTo(RestRules.Steps));
    }
}
