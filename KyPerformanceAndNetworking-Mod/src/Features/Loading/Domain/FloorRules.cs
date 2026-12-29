// FloorRules.cs - Did somebody stand on a floor, and how long is a missing one waited for? (STR-37)

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Did somebody stand on a floor, and how long is a missing one waited for (STR-37)? The game only looks for the
///     ground at the place of the last logout. A floor that comes later lets him fall into the cellar.
/// </summary>
internal static class FloorRules
{
    /// <summary>The server has sent everything: what is missing now was most likely taken away.</summary>
    internal const double PatienceSure = 3d;

    /// <summary>A server without the mod does not say whether something still comes.</summary>
    internal const double PatienceUnsure = 20d;

    /// <summary>So long after a loading screen he is held up.</summary>
    internal const double HoldSeconds = 10d;

    // a step of a stair, a stone or a bump of the ground is no floor
    private const float LeastHeight = 0.6f;

    // who swims has his feet below the water, who stands on a deck or a jetty above it
    private const float Wet = 0.2f;
    private const float Sunk = 0.3f;

    // farther away he went there himself
    private const float Beside = 1.5f;

    /// <summary>Is this place so high above ground and water that he must have stood on something?</summary>
    internal static bool IsOnFloor(float height, float ground, float water)
    {
        return RuleLog.Decision("FloorRules.IsOnFloor", height > ground + LeastHeight && height > water + Wet);
    }

    /// <param name="sure">Has the server said that everything near was sent, or is this PC the server?</param>
    /// <param name="missingFor">Seconds since everything else stood there.</param>
    internal static bool Waits(bool sure, double missingFor)
    {
        return RuleLog.Decision("FloorRules.Waits", missingFor < (sure ? PatienceSure : PatienceUnsure));
    }

    /// <summary>
    ///     Must he be put back to where the loading screen left him? Only who sinks straight down, soon after it.
    /// </summary>
    /// <param name="seconds">Seconds since the screen went away.</param>
    /// <param name="mayCome">May something near him still come?</param>
    /// <param name="down">How far below that place he is, in metres.</param>
    /// <param name="aside">How far he is from it to the side, in metres.</param>
    internal static bool PutsBack(double seconds, bool mayCome, float down, float aside)
    {
        bool sinks = down > Sunk && aside < Beside;
        return RuleLog.Decision("FloorRules.PutsBack", sinks && mayCome && seconds < HoldSeconds);
    }
}
