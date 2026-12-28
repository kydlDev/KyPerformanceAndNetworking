// Fewer.cs - How many particles or puffs of smoke are left when there should be fewer (OPT-06, OPT-08).

using System;

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>How many particles or puffs of smoke are left when there should be fewer (OPT-06, OPT-08).</summary>
internal static class Fewer
{
    private const long OneOf = 3L;

    /// <summary>The share of smoke and dust that stays.</summary>
    internal const float SmokeShare = 1f / 3f;

    /// <summary>The share of bees that stays.</summary>
    internal const float BeeShare = 1f / 4f;

    // more cover than this around a fire, and its smoke may gather there
    private const float MostCover = 0.3f;

    /// <summary>A number of particles made at once. Expected outcome: never none where there were some.</summary>
    internal static float Count(float usual, float share)
    {
        return RuleLog.Decision("Fewer.Count", usual <= 0f ? usual : Math.Max(1f, usual * share));
    }

    /// <summary>Is this the one puff of smoke in every so many that is made?</summary>
    /// <param name="made">Puffs asked for so far.</param>
    internal static bool IsKept(long made)
    {
        return RuleLog.Decision("Fewer.IsKept", made % OneOf == 0L);
    }

    /// <summary>Can smoke hurt nobody here? Not under a roof, and not between walls.</summary>
    internal static bool IsOpen(bool underRoof, float cover)
    {
        return RuleLog.Decision("Fewer.IsOpen", !underRoof && cover <= MostCover);
    }
}
