// RoofRules.cs - Does a part of a building keep the weather out of what is below it? (REN-28)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Does a part of a building keep the weather out of what is below it (REN-28)? For the game a floor of wood lets
///     the rain through, but a storm in the room under it is what the player does not want to see. Only a grate stays
///     open, and beams, walls and torches are no roof.
/// </summary>
internal static class RoofRules
{
    /// <summary>A floor is at least so wide and long, in metres.</summary>
    internal const float FloorSide = 0.95f;

    /// <summary>A floor is at most so thick, in metres.</summary>
    internal const float FloorThickness = 0.5f;

    /// <summary>Expected outcome: true for every roof and for every floor without holes.</summary>
    /// <param name="leaks">Does the game let rain through it?</param>
    /// <param name="grate">Is it a grate, so one sees through it?</param>
    /// <param name="size">Its size along the three axes in metres; the second one is the height.</param>
    internal static bool Covers(bool leaks, bool grate, (float X, float Y, float Z) size)
    {
        bool floor = size is { X: >= FloorSide, Z: >= FloorSide, Y: <= FloorThickness };
        return RuleLog.Decision("RoofRules.Covers", !leaks || (floor && !grate));
    }
}
