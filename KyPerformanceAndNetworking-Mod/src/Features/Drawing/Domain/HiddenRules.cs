// HiddenRules.cs - When is a thing behind walls not drawn? (REN-05)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     When is a thing behind walls not drawn (REN-05)? After several looks from the camera to different places of it
///     all ended at a wall. One look that reaches it brings it back at once.
/// </summary>
internal static class HiddenRules
{
    /// <summary>So many looks in a row see nothing. Together they reach every <see cref="Place" />.</summary>
    internal const int Looks = 3;

    /// <summary>Rays of one look.</summary>
    internal const int Rays = 4;

    /// <summary>Nearer than this a thing is always drawn.</summary>
    internal const float Beside = 3f;

    // a thing nearer than this still throws its shadow, which can fall through a door
    private const float ShadowReach = 10f;
    private const float Sway = 0.1f;
    private const float SecondsUntilCalm = 1.5f;
    private const int Places = 9;
    private const float Inside = 0.85f;

    /// <summary>How many looks in a row saw nothing.</summary>
    internal static int Next(int misses, bool seen)
    {
        int more = misses < Looks ? misses + 1 : Looks;
        return RuleLog.Decision("HiddenRules.Next", seen ? 0 : more);
    }

    internal static bool IsHidden(int misses)
    {
        return RuleLog.Decision("HiddenRules.IsHidden", misses >= Looks);
    }

    /// <summary>Is the camera somewhere else than before? It always sways a little.</summary>
    internal static bool HasMoved(float metres)
    {
        return RuleLog.Decision("HiddenRules.HasMoved", metres > Sway);
    }

    /// <summary>Has the camera stood still so long that everything was looked at from here?</summary>
    internal static bool IsCalm(float seconds)
    {
        return RuleLog.Decision("HiddenRules.IsCalm", seconds > SecondsUntilCalm);
    }

    /// <summary>Does it still throw its shadow while it is hidden?</summary>
    internal static bool KeepsShadow(float distance)
    {
        return RuleLog.Decision("HiddenRules.KeepsShadow", distance < ShadowReach);
    }

    /// <summary>
    ///     Where a ray goes: the middle and the eight corners in turn, a little inside. -1 to 1 for each direction.
    /// </summary>
    /// <param name="look">The number of the look.</param>
    /// <param name="ray">The number of the ray in it.</param>
    internal static (float X, float Y, float Z) Place(int look, int ray)
    {
        int place = (look * Rays + ray) % Places;
        (float, float, float) result = place == Places - 1
            ? (0f, 0f, 0f)
            : (Side(place & 1), Side(place & 2), Side(place & 4));
        return RuleLog.Decision("HiddenRules.Place", result);
    }

    private static float Side(int bit)
    {
        return RuleLog.Decision("HiddenRules.Side", bit == 0 ? -Inside : Inside);
    }
}
