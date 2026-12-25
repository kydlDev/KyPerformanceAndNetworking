// ShieldRulesTests.cs - unit tests of magic shields (FIX-21).

using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ShieldRulesTests
{
    [TestCase(100f, 0f, 0f, 100f)]
    [TestCase(100f, 60f, 0f, 40f)]
    [TestCase(100f, 30f, 30f, 40f)]
    [TestCase(60f, 60f, 0f, 0f)]
    [TestCase(50f, 60f, 0f, 0f)]
    [TestCase(50f, -10f, 0f, 50f)]
    public void Loss_IsOnlyWhatHurts(float all, float wood, float rock, float expected)
    {
        Assert.That(ShieldRules.Loss(all, wood, rock), Is.EqualTo(expected));
    }

    [TestCase(0L, 7L, SkillGoesTo.Wearer)]
    [TestCase(7L, 7L, SkillGoesTo.Wearer)]
    [TestCase(8L, 7L, SkillGoesTo.Caster)]
    public void Skill_GoesToThePlayerWhoCastIt(long caster, long wearersPc, object expected)
    {
        Assert.That(ShieldRules.Skill(caster, wearersPc), Is.EqualTo(expected));
    }
}
