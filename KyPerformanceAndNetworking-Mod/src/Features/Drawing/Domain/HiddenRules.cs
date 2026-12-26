// HiddenRules.cs - When is a thing behind walls not drawn? (REN-05)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     When is a thing behind walls not drawn (REN-05)? After several looks from the camera to different places of it
///     all ended at a wall. One look that reaches it brings it back at once.
/// </summary>
internal static class HiddenRules
{
    /// <summary>So many looks in a row see nothing. Together they reach every <see cref="Place" />.</summary>
    internal const int Looks = 3;

    /// <summary>A ray goes to one of so many places of a thing.</summary>
    internal const int Places = Steps * Steps * Steps;

    /// <summary>Rays of one look.</summary>
    internal const int Rays = 9;

    /// <summary>Nearer than this a thing is always drawn.</summary>
    internal const float Beside = 3f;

    // a thing nearer than this still throws its shadow, which can fall through a door
    private const float ShadowReach = 10f;
    private const float Sway = 0.1f;
    private const float SecondsUntilCalm = 1.5f;
    private const int FewCores = 4;
    private const double LongRest = 4d;
    private const double ShortRest = 2d;
    private const float Inside = 0.85f;
    private const int Steps = 3;

    /// <summary>How many looks in a row saw nothing.</summary>
    internal static int Next(int misses, bool seen)
    {
        int more = misses < Looks ? misses + 1 : Looks;
        int result = seen ? 0 : more;
        if (RuleLog.Take("HiddenRules.Next", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"HiddenRules.Next: seen={seen}, returns {result}");
        }

        return result;
    }

    internal static bool IsHidden(int misses)
    {
        bool hidden = misses >= Looks;
        if (RuleLog.Take("HiddenRules.IsHidden", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"HiddenRules.IsHidden: {misses} miss(es), returns {hidden}");
        }

        return hidden;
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

    /// <summary>
    ///     From the begin of one search to the next, as a multiple of the time it takes: a PC with few cores needs them
    ///     for the game.
    /// </summary>
    internal static double Rest(int cores)
    {
        return RuleLog.Decision("HiddenRules.Rest", cores <= FewCores ? LongRest : ShortRest);
    }

    /// <summary>Does it still throw its shadow while it is hidden?</summary>
    internal static bool KeepsShadow(float distance)
    {
        return RuleLog.Decision("HiddenRules.KeepsShadow", distance < ShadowReach);
    }

    /// <summary>
    ///     Where a ray goes: three steps in each direction, a little inside. So one look goes to places all over it. -1
    ///     to 1 for each direction.
    /// </summary>
    /// <param name="look">The number of the look.</param>
    /// <param name="ray">The number of the ray in it.</param>
    internal static (float X, float Y, float Z) Place(int look, int ray)
    {
        int place = (look + ray * Looks) % Places;
        (float, float, float) result = (Side(place), Side(place / Steps), Side(place / (Steps * Steps)));
        if (RuleLog.Take("HiddenRules.Place", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"HiddenRules.Place: look {look}, ray {ray}, returns {result}");
        }

        return result;
    }

    private static float Side(int step)
    {
        float side = (step % Steps - 1) * Inside;
        if (RuleLog.Take("HiddenRules.Side", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"HiddenRules.Side: returns {side}");
        }

        return side;
    }
}
