// RivalRulesTests.cs - unit tests: who does the work when another mod replaces the same game method (FND-05).

using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class RivalRulesTests
{
    private const int Same = RivalRules.SameKindFrom;

    [Test]
    public void Decide_AnotherPerformanceMod_IsMoved()
    {
        Assert.That(RivalRules.Decide("WearNTear.UpdateSupport", false, Same), Is.EqualTo(RivalAnswer.TheOtherMoves));
        Assert.That(RivalRules.Decide("Smelter.UpdateSmelter", false, Same), Is.EqualTo(RivalAnswer.TheOtherMoves));
    }

    [Test]
    public void Decide_AGameplayMod_KeepsItsPart()
    {
        Assert.That(RivalRules.Decide("Player.GetClosestPlayer", false, Same - 1), Is.EqualTo(RivalAnswer.BothStay));
        Assert.That(RivalRules.Decide("Player.AutoPickup", false, 1), Is.EqualTo(RivalAnswer.WeMakeRoom),
            "the item would be asked for twice");
    }

    [Test]
    public void Decide_WhereHalfAModCouldDoDamage_NobodyIsMoved()
    {
        Assert.That(RivalRules.LeftAlone.Select(method => RivalRules.Decide(method, false, 100)),
            Has.None.EqualTo(RivalAnswer.TheOtherMoves));
        Assert.That(RivalRules.Decide("ZDO.Serialize", false, 100), Is.EqualTo(RivalAnswer.WeMakeRoom));
        Assert.That(RivalRules.Decide("ZNetScene.RemoveObjects", false, 100), Is.EqualTo(RivalAnswer.BothStay));
    }

    [Test]
    public void Decide_ThePlayerWantsRoomForOthers_OursGoesEverywhere()
    {
        Assert.That(RivalRules.Decide("WearNTear.UpdateSupport", true, 100), Is.EqualTo(RivalAnswer.WeMakeRoom));
        Assert.That(RivalRules.Decide("Player.GetClosestPlayer", true, 1), Is.EqualTo(RivalAnswer.WeMakeRoom));
    }
}
