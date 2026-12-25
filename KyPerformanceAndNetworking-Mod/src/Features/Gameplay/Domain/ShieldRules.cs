// ShieldRules.cs - What a magic shield loses, and who gets the skill when it breaks (FIX-21).

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>Who gets the skill when a magic shield breaks.</summary>
internal enum SkillGoesTo
{
    /// <summary>The one who wears it. In the game always, here only without a player who cast it.</summary>
    Wearer,

    /// <summary>The player who cast it, on another PC.</summary>
    Caster
}

/// <summary>What a magic shield loses, and who gets the skill when it breaks (FIX-21).</summary>
internal static class ShieldRules
{
    /// <summary>
    ///     Expected outcome: only what would hurt the one who wears it. An axe also carries its strength against wood,
    ///     a pickaxe that against rock. Neither ever hurts a creature, but the shield loses both.
    /// </summary>
    internal static float Loss(float all, float wood, float rock)
    {
        float harmless = (wood > 0f ? wood : 0f) + (rock > 0f ? rock : 0f);
        float loss = all > harmless ? all - harmless : 0f;
        RuleLog.Verbose($"ShieldRules.Loss: all={all:0.0}, wood={wood:0.0}, rock={rock:0.0}, returns {loss:0.0}");
        return loss;
    }

    /// <summary>Zero is nobody: a caster that is no player, or one that is not known.</summary>
    internal static SkillGoesTo Skill(long caster, long wearersPc)
    {
        SkillGoesTo result = caster != 0L && caster != wearersPc ? SkillGoesTo.Caster : SkillGoesTo.Wearer;
        RuleLog.Verbose($"ShieldRules.Skill: caster={caster}, wearer={wearersPc}, returns {result}");
        return result;
    }
}
