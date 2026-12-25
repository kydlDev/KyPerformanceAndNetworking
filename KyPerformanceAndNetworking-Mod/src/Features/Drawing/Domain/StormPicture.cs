// StormPicture.cs - Would a flake or a cloud of a storm be seen inside a house? (REN-28)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Would a flake or a cloud of a storm be seen inside a house (REN-28)? A flake is a point. A cloud of a snowstorm
///     is a flat picture up to 32 m wide that always faces the camera: with its middle outside it still reaches through
///     the wall. It may show nothing inside (user 2026-12-25), so it goes when it covers any place of the room in view.
/// </summary>
internal static class StormPicture
{
    /// <summary>Anything smaller is a point.</summary>
    internal const float Small = 0.5f;

    /// <summary>Expected outcome: true when it must not be drawn.</summary>
    /// <param name="middle">Where it is.</param>
    /// <param name="size">How wide it is, in metres.</param>
    /// <param name="view">The place and the directions of the camera.</param>
    /// <param name="room">What the camera sees of the room.</param>
    /// <param name="indoors">Is this place below a roof or an upper floor?</param>
    internal static bool IsInHouse((float X, float Y, float Z) middle, float size, StormView view, RoomInView room,
        Func<float, float, float, bool> indoors)
    {
        bool inside = indoors(middle.X, middle.Y, middle.Z) ||
                      (size > Small && view.InHouse && room.IsCoveredBy(view.Away(middle), middle, size));
        return RuleLog.Decision("StormPicture.IsInHouse", inside);
    }
}
