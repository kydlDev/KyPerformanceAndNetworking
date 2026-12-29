// HuntedFirst.cs - The player a creature hunts runs it, when his PC and his line are good enough (OWN-01).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     The player a creature hunts runs it, when his PC and his line are good enough (OWN-01). His own blocks and
///     dodges are then judged without any delay.
/// </summary>
internal static class HuntedFirst
{
    /// <summary>A longer way to the server and back, in milliseconds, is a bad line.</summary>
    internal const double LongDelay = 250d;

    /// <summary>Nobody.</summary>
    internal const long Nobody = 0L;

    /// <summary>Can he run creatures without the others suffering from it?</summary>
    internal static bool IsHealthy(PlayerPc player)
    {
        bool healthy = !player.Silent && player.Penalty < PcHealth.StruggleCosts && player.Delay <= LongDelay;
        return RuleLog.Decision("HuntedFirst.IsHealthy", healthy);
    }

    /// <summary>Expected outcome: the hunted player when he should run it, else nobody and the costs decide.</summary>
    /// <param name="hunted">Whom the creature hunts, as its owner says.</param>
    /// <param name="players">Everybody the server knows, as this creature sees them.</param>
    internal static long Pick(long hunted, IReadOnlyCollection<PlayerPc> players)
    {
        bool can = hunted != Nobody && players.Any(player => player.Id == hunted &&
                                                             player.Distance < OwnerScore.Far && player.CanRun &&
                                                             IsHealthy(player));
        return RuleLog.Decision("HuntedFirst.Pick", can ? hunted : Nobody);
    }

    /// <summary>
    ///     Are there players near the creature, and all of them have a bad PC or a bad line? How often that happens
    ///     decides whether the server should ever run creatures itself (OWN-13).
    /// </summary>
    internal static bool HasOnlyBadOnes(IReadOnlyCollection<PlayerPc> players)
    {
        var near = players.Where(player => player.Distance < OwnerScore.Far).ToList();
        return RuleLog.Decision("HuntedFirst.HasOnlyBadOnes", near.Count > 0 && !near.Any(IsHealthy));
    }
}
