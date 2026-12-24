// HitRules.cs - Does a hit count when its attacker is not there on the PC of the one who was hit? (OWN-06)

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>Does a hit count when its attacker is not there on the PC of the one who was hit (OWN-06)?</summary>
internal static class HitRules
{
    /// <summary>
    ///     The game throws such a hit away. A creature can always be hit. For a player it must be sure that no other
    ///     player hit him, because the rules for fights between players need to know the attacker.
    /// </summary>
    /// <param name="victimIsPlayer">Was a player hit?</param>
    /// <param name="attackerKnown">Is there at least a record of the attacker?</param>
    /// <param name="attackerIsPlayer">Is that record a player's?</param>
    internal static bool Counts(bool victimIsPlayer, bool attackerKnown, bool attackerIsPlayer)
    {
        return RuleLog.Decision("HitRules.Counts", !victimIsPlayer || (attackerKnown && !attackerIsPlayer));
    }
}
