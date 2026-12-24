// WorldEdge.cs - Where the sea of the world ends, and whether a fish stays inside (OPT-02).

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>Where the sea of the world ends, and whether a fish stays inside (OPT-02).</summary>
internal static class WorldEdge
{
    /// <summary>Metres from the middle of the world to the end of the water.</summary>
    internal const float Radius = 10500f;

    /// <summary>Does everything a fish swims to lie inside the world?</summary>
    /// <param name="distance">Metres from the middle of the world to the place it would live at.</param>
    /// <param name="swimRange">Metres it swims away from that place.</param>
    internal static bool Holds(float distance, float swimRange)
    {
        return RuleLog.Decision("WorldEdge.Holds", distance + swimRange <= Radius);
    }
}
