// RaidArea.cs - Does a place belong to a raid? (FIX-24)

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>Does a place belong to a raid (FIX-24)?</summary>
internal static class RaidArea
{
    /// <summary>Expected outcome: true inside the circle of the raid, measured flat like the game does.</summary>
    internal static bool Holds(float east, float north, float range)
    {
        return RuleLog.Decision("RaidArea.Holds", east * east + north * north < range * range);
    }
}
