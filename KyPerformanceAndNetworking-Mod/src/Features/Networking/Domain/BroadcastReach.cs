// BroadcastReach.cs - Can a message about one object matter to a player who is so far away? (NET-14)

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Can a message about one object matter to a player who is so far away (NET-14)? A game drops such a message when
///     the object is not in its scene, and a scene never reaches further than the longest view distance.
/// </summary>
internal static class BroadcastReach
{
    /// <summary>
    ///     Zones between player and object at most: with seven between them they are at most eight zones of 64 m apart,
    ///     512 m (user, 2026-12-27). That is also the longest view in the game's settings.
    /// </summary>
    internal const int Farthest = 7;

    /// <summary>Zones added, because the known position of a player is a moment old.</summary>
    internal const int Spare = 2;

    /// <summary>Expected outcome: false only when the object cannot be in his scene.</summary>
    /// <param name="zonesX">Zones between them, west to east.</param>
    /// <param name="zonesY">Zones between them, south to north.</param>
    /// <param name="view">
    ///     How many zones far this player has such objects; a mod can make it longer than the game does, then he gets
    ///     what he sees.
    /// </param>
    internal static bool Matters(int zonesX, int zonesY, int view)
    {
        int reach = Math.Max(view, Math.Min(Farthest, view + Spare));
        bool matters = Math.Max(Math.Abs(zonesX), Math.Abs(zonesY)) <= reach;
        if (RuleLog.Due("BroadcastReach.Matters", RuleLog.DetailSeconds))
        {
            RuleLog.Every("BroadcastReach.Matters", RuleLog.DetailSeconds,
                $"BroadcastReach.Matters: {zonesX}/{zonesY} zones apart, reach={reach} -> {matters}");
        }

        return matters;
    }
}
