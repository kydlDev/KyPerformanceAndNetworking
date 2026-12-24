// HarvestRules.cs - Does a harvested crop go into the inventory or fall to the ground? (OPT-05)

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>Does a harvested crop go into the inventory or fall to the ground (OPT-05)?</summary>
internal static class HarvestRules
{
    /// <summary>The same two limits as the game's own automatic pickup: a free place, and not too heavy.</summary>
    internal static bool FitsInBag(bool hasPlace, float carried, float added, float limit)
    {
        return RuleLog.Decision("HarvestRules.FitsInBag", hasPlace && carried + added <= limit);
    }

    /// <summary>Only what this player picked himself, in an area his own PC takes care of.</summary>
    internal static bool IsOwnHarvest(bool crop, long picker, long self)
    {
        return RuleLog.Decision("HarvestRules.IsOwnHarvest", crop && picker == self);
    }
}
