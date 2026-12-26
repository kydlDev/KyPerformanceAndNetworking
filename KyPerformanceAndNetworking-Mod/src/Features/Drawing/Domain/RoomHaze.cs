// RoomHaze.cs - How dense is the haze of the weather while the player is in a house? (REN-29)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How dense is the haze of the weather while the player is in a house (REN-29)? The game fills rooms with the same
///     haze as the open field: in a snowstorm 40 % of a wall ten metres away is gone in it. It changes slowly, so
///     nobody sees a step at the door.
/// </summary>
internal static class RoomHaze
{
    /// <summary>The haze of quiet weather. More than this does not get into a house.</summary>
    internal const float Quiet = 0.01f;

    private const float PerSecond = 0.5f;

    /// <summary>How far the air has cleared after some time: 0 is the game's haze, 1 the clear room.</summary>
    /// <param name="now">How far it has cleared so far.</param>
    /// <param name="inHouse">Is the player in a house?</param>
    /// <param name="seconds">The time since the last look.</param>
    internal static float Next(float now, bool inHouse, float seconds)
    {
        float step = (inHouse ? PerSecond : -PerSecond) * seconds;
        return RuleLog.Decision("RoomHaze.Next", Math.Max(0f, Math.Min(1f, now + step)));
    }

    /// <summary>Expected outcome: never more than the weather's own haze, and quiet weather stays as it is.</summary>
    /// <param name="weather">The haze the game wants.</param>
    /// <param name="cleared">How far the air has cleared, 0 to 1.</param>
    internal static float Density(float weather, float cleared)
    {
        float result = weather <= Quiet ? weather : weather + (Quiet - weather) * cleared;
        return RuleLog.Decision("RoomHaze.Density", result);
    }
}
