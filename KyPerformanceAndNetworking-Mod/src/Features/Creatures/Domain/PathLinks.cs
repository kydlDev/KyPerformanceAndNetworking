// PathLinks.cs - How long may an unused piece of the path map stay? (SIM-12)

using System;

namespace KyPerformanceAndNetworking.Features.Creatures.Domain;

/// <summary>
///     How long may an unused piece of the path map stay (SIM-12)? The engine has room for 65,535 links between the
///     pieces, for all kinds of creatures together. When they are used up, new pieces are not connected any more and
///     creatures stand at invisible borders.
/// </summary>
internal static class PathLinks
{
    /// <summary>What the engine can hold.</summary>
    internal const int Most = 65535;

    /// <summary>Up to here everything stays as in the game.</summary>
    internal const int Plenty = 40000;

    /// <summary>From here on pieces go as fast as they may.</summary>
    internal const int Tight = 60000;

    /// <summary>The shortest time, in seconds; a creature uses its pieces more often than that.</summary>
    internal const float Shortest = 6f;

    /// <param name="links">How many links there are.</param>
    /// <param name="usual">The game's own time, in seconds.</param>
    internal static float Keep(int links, float usual)
    {
        float full = Math.Max(0f, Math.Min(1f, (float)(links - Plenty) / (Tight - Plenty)));
        return RuleLog.Decision("PathLinks.Keep", usual - full * Math.Max(0f, usual - Shortest));
    }
}
