// GroundFollow.cs - Figures of others follow the ground between two messages (MOT-05).

using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Motion.Infrastructure;

/// <summary>
///     Figures of others follow the ground between two messages (MOT-05). When messages are rare, a straight line
///     between two places goes through the top of a hill.
/// </summary>
internal static class GroundFollow
{
    // nearer messages leave no hill between them
    private const double RareSeconds = 0.12d;

    /// <summary>Has its own switch: MOT-05.</summary>
    internal static bool IsOn { get; private set; }

    internal static void Switch(bool on)
    {
        RuleLog.Verbose($"GroundFollow.Switch: {on}");
        IsOn = on;
    }

    internal static bool IsNeeded(double gap)
    {
        bool needed = IsOn && gap > RareSeconds;
        GroundFollowFeature.Hills.Counter.Count(needed);
        return RuleLog.Decision("GroundFollow.IsNeeded", needed);
    }

    /// <summary>The height of the ground; none where no ground is loaded.</summary>
    internal static bool TryGround(Vector3 at, out float height)
    {
        return RuleLog.Decision("GroundFollow.TryGround", Heightmap.GetHeight(at, out height));
    }
}
