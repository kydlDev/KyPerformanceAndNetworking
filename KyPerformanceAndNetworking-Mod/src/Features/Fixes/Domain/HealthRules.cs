// HealthRules.cs - What to store instead of a health value that is not a number (FIX-05).

namespace KyPerformanceAndNetworking.Features.Fixes.Domain;

/// <summary>
///     What to store instead of a health value that is not a number (FIX-05). With such a value a creature can never
///     die, because every comparison with it is false.
/// </summary>
internal static class HealthRules
{
    private const float Alive = 1f;

    /// <summary>
    ///     Expected outcome: the wanted value when it is a number; else the current one; else a dead creature, or a
    ///     player with full health.
    /// </summary>
    internal static float Usable(float wanted, float current, float most, bool player)
    {
        float full = float.IsNaN(most) ? Alive : most;
        float restored = player ? full : 0f;
        float known = float.IsNaN(current) ? restored : current;
        float usable = float.IsNaN(wanted) ? known : wanted;
        RuleLog.Verbose($"HealthRules.Usable: wanted={wanted}, current={current}, player={player} -> {usable}");
        return usable;
    }
}
