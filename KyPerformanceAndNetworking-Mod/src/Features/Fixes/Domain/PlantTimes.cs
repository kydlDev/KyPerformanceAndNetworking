// PlantTimes.cs - When is a plant looked at again? (FIX-08, SIM-16)

namespace KyPerformanceAndNetworking.Features.Fixes.Domain;

/// <summary>
///     When is a plant looked at again (FIX-08, SIM-16)? The game sets a time ten seconds ahead and then compares it
///     the wrong way round: it looks at the plant in every round until then, and never again after it.
/// </summary>
internal static class PlantTimes
{
    /// <summary>Is the time of this plant over?</summary>
    /// <param name="now">The time of this round, in seconds.</param>
    /// <param name="next">The time the game has set for it.</param>
    internal static bool IsDue(float now, float next)
    {
        bool result = now >= next;
        return RuleLog.Decision("PlantTimes.IsDue", result);
    }
}
