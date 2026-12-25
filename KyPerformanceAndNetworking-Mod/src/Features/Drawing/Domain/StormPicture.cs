// StormPicture.cs - Would a flake or a cloud of a storm be seen inside a house? (REN-28)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Would a flake or a cloud of a storm be seen inside a house (REN-28)? A flake is a point. A cloud of a snowstorm
///     is a flat picture up to 32 m wide that always faces the camera: with its middle outside it still reaches through
///     the wall. So the room is looked at where the picture stands, in the middle of the view and on both sides of it.
/// </summary>
internal static class StormPicture
{
    /// <summary>Anything smaller is a point.</summary>
    internal const float Small = 2f;

    // how far to the side the view reaches, for every metre away
    private const float ViewSide = 0.8f;

    /// <summary>Expected outcome: true when it must not be drawn.</summary>
    /// <param name="middle">Where it is.</param>
    /// <param name="size">How wide it is, in metres.</param>
    /// <param name="view">The place and the directions of the camera.</param>
    /// <param name="indoors">Is this place below a roof or an upper floor?</param>
    internal static bool IsInHouse((float X, float Y, float Z) middle, float size, StormView view,
        Func<float, float, float, bool> indoors)
    {
        bool inside = indoors(middle.X, middle.Y, middle.Z);
        if (!inside && size > Small && view.InHouse)
        {
            float away = view.Away(middle);
            inside = away > 0f && (Reaches(middle, size, view.At(away, 0f), indoors) ||
                                   Reaches(middle, size, view.At(away, -away * ViewSide), indoors) ||
                                   Reaches(middle, size, view.At(away, away * ViewSide), indoors));
        }

        return RuleLog.Decision("StormPicture.IsInHouse", inside);
    }

    private static bool Reaches((float X, float Y, float Z) middle, float size, (float X, float Y, float Z) place,
        Func<float, float, float, bool> indoors)
    {
        float x = place.X - middle.X;
        float y = place.Y - middle.Y;
        float z = place.Z - middle.Z;
        bool result = x * x + y * y + z * z < size * size / 4f && indoors(place.X, place.Y, place.Z);
        return RuleLog.Decision("StormPicture.Reaches", result);
    }
}
