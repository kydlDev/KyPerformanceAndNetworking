// CreationOrder.cs - What is created first when a place comes into reach? (D-028)

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     What is created first when a place comes into reach (D-028)? The game creates every wall of a city before the
///     first animal and the first chest, however near they are. Here a ring around the player is finished first: its
///     walls and floors, those of the next ring, and then what stands on them, so nothing falls through a floor.
/// </summary>
internal static class CreationOrder
{
    /// <summary>So many rings are finished one after the other when only the near ones are.</summary>
    internal const int NearRings = 4;

    // the game's kinds: 3 the ground, 2 solid things, 1 urgent ones, 0 all others
    private const int Ground = 3;
    private const int Solid = 2;
    private const int First = 1000;
    private const int PerRing = 10;
    private const int AfterSolids = 5;
    private const int Beside = 1;

    /// <summary>
    ///     Off only for a comparison: beyond the near rings the game's order counts. Then a far block of buildings gets
    ///     its walls early and the rest at the very end, and its one model is made twice.
    /// </summary>
    internal static bool AllRings { get; set; } = true;

    /// <summary>The higher ones come first.</summary>
    /// <param name="kind">The game's kind of the object.</param>
    /// <param name="ring">Its ring around the player, 0 is the innermost.</param>
    /// <param name="beside">The last ring of the cells beside it: a floor reaches over the border.</param>
    internal static int Rank(int kind, int ring, int beside)
    {
        int rank = kind;
        if (kind >= Ground)
        {
            rank = First + kind;
        }
        else if (kind == Solid && (AllRings || ring <= NearRings))
        {
            rank = First - ring * PerRing;
        }
        else if (kind < Solid && (AllRings || ring < NearRings))
        {
            // after the solid things of all cells beside its own
            rank = First - beside * PerRing - AfterSolids + kind;
        }
        else
        {
            // far away: the game's order
        }

        return RuleLog.Decision("CreationOrder.Rank", rank);
    }

    /// <summary>
    ///     May somebody in this zone go into a dungeon of that one soon? Its inside is only created then (REN-06).
    /// </summary>
    internal static bool IsNearInside(int east, int north, int playerEast, int playerNorth)
    {
        bool near = Math.Abs(east - playerEast) <= Beside && Math.Abs(north - playerNorth) <= Beside;
        return RuleLog.Decision("CreationOrder.IsNearInside", near);
    }
}
