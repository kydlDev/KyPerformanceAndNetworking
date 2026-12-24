// BroadcastReach.cs - Can a message about one object matter to a player who is so far away? (NET-14)

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Can a message about one object matter to a player who is so far away (NET-14)? A game drops such a message when
///     the object is not in its scene, and a scene never reaches further than the longest view distance.
/// </summary>
internal static class BroadcastReach
{
    /// <summary>Zones from the player to the edge of the longest view distance in the game's settings.</summary>
    internal const int LongestView = 7;

    /// <summary>Zones added, because the known position of a player is a moment old.</summary>
    internal const int Spare = 2;

    /// <summary>Expected outcome: false only when the object cannot be in his scene.</summary>
    /// <param name="zonesX">Zones between them, west to east.</param>
    /// <param name="zonesY">Zones between them, south to north.</param>
    /// <param name="ownView">This server's own view distance; mods can make it longer than the game's.</param>
    internal static bool Matters(int zonesX, int zonesY, int ownView)
    {
        int reach = Math.Max(LongestView, ownView) + Spare;
        bool matters = Math.Max(Math.Abs(zonesX), Math.Abs(zonesY)) <= reach;
        if (RuleLog.Due("BroadcastReach.Matters", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BroadcastReach.Matters", RuleLog.DetailSeconds,
                $"BroadcastReach.Matters: {zonesX}/{zonesY} zones apart, reach={reach} -> {matters}");
        }

        return matters;
    }
}
