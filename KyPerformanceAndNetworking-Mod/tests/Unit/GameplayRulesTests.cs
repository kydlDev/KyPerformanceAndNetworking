// GameplayRulesTests.cs - The rules behind the optional changes of the gameplay (OPT-01, 02, 05, 06, 08).

using System.Linq;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

[TestFixture]
public class GameplayRulesTests
{
    [TestCase(10480f, 20f, true)]
    [TestCase(10481f, 20f, false)]
    [TestCase(200f, 20f, true)]
    [TestCase(10600f, 0f, false)]
    public void Fish_LivesOnlyWhereItCannotLeaveTheWorld(float distance, float range, bool expected)
    {
        Assert.That(WorldEdge.Holds(distance, range), Is.EqualTo(expected));
    }

    [TestCase(true, 290f, 10f, 300f, true)]
    [TestCase(true, 290f, 10.5f, 300f, false)]
    [TestCase(false, 0f, 1f, 300f, false)]
    public void Crop_FallsWhenThereIsNoPlaceOrItIsTooHeavy(bool place, float carried, float added, float limit,
        bool expected)
    {
        Assert.That(HarvestRules.FitsInBag(place, carried, added, limit), Is.EqualTo(expected));
    }

    [TestCase(true, 7L, 7L, true)]
    [TestCase(true, 7L, 8L, false)]
    [TestCase(false, 7L, 7L, false)]
    public void Crop_OfAnotherPlayerOrNoCrop_StaysTheGamesMatter(bool crop, long picker, long self, bool expected)
    {
        Assert.That(HarvestRules.IsOwnHarvest(crop, picker, self), Is.EqualTo(expected));
    }

    [Test]
    public void Potion_NeverMakesACreatureRarer()
    {
        Assert.That(LureRules.SpawnChance(20f, 0f), Is.EqualTo(20f));
        Assert.That(LureRules.SpawnChance(20f, 80f), Is.EqualTo(80f));
        Assert.That(LureRules.MostAtOnce(2, 1), Is.EqualTo(2));
        Assert.That(LureRules.LowestLevel(1, 3), Is.EqualTo(3));
    }

    [TestCase(-1f, 1f, -1f)]
    [TestCase(-1f, 0f, -1f)]
    [TestCase(-1f, 2f, 20f)]
    [TestCase(15f, 2f, 30f)]
    public void Potion_ChangesLevelsOnlyWithAFactor(float usual, float factor, float expected)
    {
        Assert.That(LureRules.LevelUpChance(usual, factor), Is.EqualTo(expected));
    }

    [TestCase(30f, 10f)]
    [TestCase(1f, 1f)]
    [TestCase(2f, 1f)]
    [TestCase(0f, 0f)]
    public void Dust_IsAThirdButNeverGone(float usual, float expected)
    {
        Assert.That(Fewer.Count(usual, Fewer.SmokeShare), Is.EqualTo(expected).Within(0.001f));
    }

    [Test]
    public void Smoke_OnePuffInThreeStays()
    {
        Assert.That(Enumerable.Range(0, 300).Count(puff => Fewer.IsKept(puff)), Is.EqualTo(100));
    }

    [TestCase(false, 0f, true)]
    [TestCase(false, 0.3f, true)]
    [TestCase(false, 0.5f, false)]
    [TestCase(true, 0f, false)]
    public void Smoke_ThatCanGatherIsNeverLeftOut(bool roof, float cover, bool open)
    {
        Assert.That(Fewer.IsOpen(roof, cover), Is.EqualTo(open));
    }
}
