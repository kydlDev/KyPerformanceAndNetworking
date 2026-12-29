// PlacesInReach.cs - When does a traveller come to a place? (STR-25)

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>When does a traveller come to a place (STR-25)?</summary>
internal static class PlacesInReach
{
    /// <summary>Seconds a model is wanted before he is there.</summary>
    internal const float AheadSeconds = 60f;

    /// <summary>Metres: no place farther away than that.</summary>
    internal const float Reach = 320f;

    /// <summary>Metres to each side of his way.</summary>
    internal const float Side = 80f;

    /// <summary>He does not come.</summary>
    internal const float Never = float.PositiveInfinity;

    // slower is no journey, faster is a portal
    private const float Slowest = 3f, Fastest = 200f;

    /// <summary>Is he on a journey?</summary>
    internal static bool Travels(float speed)
    {
        return RuleLog.Decision("PlacesInReach.Travels", speed is >= Slowest and <= Fastest);
    }

    /// <summary>
    ///     Seconds until he is beside the place when he goes on like this. Expected outcome: never for a place behind
    ///     him, too far to the side or too far away.
    /// </summary>
    /// <param name="east">Metres from him to the place.</param>
    /// <param name="north">Metres from him to the place.</param>
    /// <param name="speedEast">Metres in a second.</param>
    /// <param name="speedNorth">Metres in a second.</param>
    internal static float Seconds(float east, float north, float speedEast, float speedNorth)
    {
        float speed = (float)Math.Sqrt(speedEast * speedEast + speedNorth * speedNorth);
        float seconds = Never;
        if (Travels(speed))
        {
            float along = (east * speedEast + north * speedNorth) / speed;
            float aside = Math.Abs(east * speedNorth - north * speedEast) / speed;
            bool comes = along is >= 0f and <= Reach && aside <= Side && along / speed <= AheadSeconds;
            seconds = comes ? along / speed : Never;
        }

        return RuleLog.Decision("PlacesInReach.Seconds", seconds);
    }
}
