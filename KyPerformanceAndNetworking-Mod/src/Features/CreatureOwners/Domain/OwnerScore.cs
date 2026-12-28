// OwnerScore.cs - What does it cost the players near a creature when this one runs it? (OWN-01)

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     What does it cost the players near a creature when this one runs it (OWN-01)? In milliseconds, less is better.
///     It counts when news of the creature reach the players who see it, not the owner's own delay, so the best owner
///     for a group is not always the one with the best line.
/// </summary>
internal static class OwnerScore
{
    /// <summary>Players so near count fully, in metres.</summary>
    internal const double Near = 30d;

    /// <summary>Farther than that they do not count.</summary>
    internal const double Far = 100d;

    /// <summary>The nearest player is most likely the one in the fight.</summary>
    internal const double NearestCounts = 2d;

    /// <summary>What a creature more costs an owner who already has many.</summary>
    internal const double PerCreature = 2d;

    /// <summary>So many creatures cost nothing extra.</summary>
    internal const int FreeCreatures = 20;

    private const double LeastWeight = 0.25d;

    /// <summary>Nobody wants a silent owner.</summary>
    internal const double SilentCosts = 10000d;

    internal static double Cost(PlayerPc owner, IReadOnlyCollection<PlayerPc> players)
    {
        var viewers = players.Where(player => player.Distance < Far).ToList();
        double nearest = viewers.Count == 0 ? 0d : viewers.Min(player => player.Distance);
        double all = viewers.Sum(player => Weight(player, nearest));
        double delay = viewers.Sum(player => Weight(player, nearest) * Way(owner, player));
        double cost = (all > 0d ? delay / all : 0d) + owner.Penalty + (owner.Silent ? SilentCosts : 0d) +
                      Math.Max(0, owner.Runs - FreeCreatures) * PerCreature;
        if (RuleLog.Due("OwnerScore.Cost", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerScore.Cost", RuleLog.DetailSeconds, $"OwnerScore.Cost: {viewers.Count} viewer(s), " +
                                                                    $"returns {cost:0}ms");
        }

        return cost;
    }

    /// <summary>The best of those who can run it. Expected outcome: 0 when nobody can.</summary>
    internal static (long Id, double Cost) Best(IReadOnlyCollection<PlayerPc> players)
    {
        (long Id, double Cost) best = players.Where(player => player.CanRun && !player.Silent)
            .Select(player => (player.Id, Cost: Cost(player, players))).OrderBy(one => one.Cost).FirstOrDefault();
        if (RuleLog.Due("OwnerScore.Best", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OwnerScore.Best", RuleLog.DetailSeconds, $"OwnerScore.Best: {players.Count} player(s), " +
                                                                    $"returns {best.Cost:0}ms");
        }

        return best;
    }

    // there and back is measured; news go one way to the server and one way on
    private static double Way(PlayerPc owner, PlayerPc viewer)
    {
        return RuleLog.Decision("OwnerScore.Wa" +
                                "y", owner.Id == viewer.Id ? 0d : (owner.Delay + viewer.Delay) / Units.Twice);
    }

    private static double Weight(PlayerPc player, double nearest)
    {
        double byDistance = player.Distance <= Near
            ? 1d
            : 1d - (1d - LeastWeight) * (player.Distance - Near) / (Far - Near);
        double result = byDistance * (player.Distance <= nearest ? NearestCounts : 1d);
        return RuleLog.Decision("OwnerScore.Weight", result);
    }
}
