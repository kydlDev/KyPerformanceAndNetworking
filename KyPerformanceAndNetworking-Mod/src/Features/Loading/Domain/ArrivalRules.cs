// ArrivalRules.cs - When may a loading screen end? (STR-17, STR-18, STR-19)

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     When may a loading screen end (STR-17)? The game waits eight seconds in any case. Here it ends when everything
///     is there; the game's own check of the ground and the objects around the spot still has the last word.
/// </summary>
internal static class ArrivalRules
{
    /// <summary>The game moves the player after two seconds; nothing can be ready before.</summary>
    internal const double Shortest = 2.5d;

    /// <summary>Without an answer from the server: at least so long, and nothing new for a while.</summary>
    internal const double ShortestUnasked = 4d;

    /// <summary>Seconds without anything new.</summary>
    internal const double Quiet = 1.5d;

    /// <summary>After this an object that cannot be created is given up (STR-18).</summary>
    internal const double GiveUp = 30d;

    /// <summary>After this an object that vanished without a word is created again (STR-27).</summary>
    internal const double LookForVanished = 8d;

    /// <summary>So long a bed may be missing before the game believes that it is gone (STR-19).</summary>
    internal const double BedWait = 10d;

    /// <summary>So long a player waits for the word of the server that everything near him was sent.</summary>
    internal const double ServerPatience = 20d;

    /// <summary>So long the screen waits for the last animal near the player at most.</summary>
    internal const double AnimalPatience = 15d;

    /// <summary>So long the screen waits for the models of the far houses at most, when all else is there.</summary>
    internal const double PicturePatience = 1d;

    /// <summary>Everything within so many rings of 16 m must stand there.</summary>
    internal const int NearRings = 4;

    /// <summary>In a very dense place it is enough when so many objects and the nearest rings are there.</summary>
    internal const int Many = 20000;

    // a ring counts from the nearest edge of a cell: with two of them 56,000 objects had to stand and the screen took
    // twelve seconds instead of seven (2026-12-27)
    internal const int DenseRings = 1;

    /// <summary>So far around him nothing may be missing when the screen goes away, in metres.</summary>
    internal const float Near = 64f;

    // the ground of a zone lies in its middle, up to 45 m away from its corner
    private const float NearGround = 112f;

    /// <summary>Must the server have sent this before the screen goes away?</summary>
    /// <param name="ground">Is it the changed ground of a zone?</param>
    /// <param name="metres">How far is it from the place he goes to?</param>
    internal static bool MustBeSent(bool ground, float metres)
    {
        return RuleLog.Decision("ArrivalRules.MustBeSent", metres <= (ground ? NearGround : Near));
    }

    /// <summary>
    ///     Is enough there to end the loading screen, although far things are still missing (STR-29)? Coming back to a
    ///     base of 117,000 objects the screen was black for 27 s, until the last one stood there (2026-12-27).
    /// </summary>
    /// <param name="knowsAll">Were all records around the place looked at?</param>
    /// <param name="firstRing">The nearest ring in which something is still missing.</param>
    /// <param name="standing">So many objects are there.</param>
    /// <param name="made">
    ///     So many were made behind this screen: the nearest twenty thousand are enough (user, 2026-12-27), as long as
    ///     nothing is missing right around him.
    /// </param>
    internal static bool NearIsThere(bool knowsAll, int firstRing, int standing, int made = 0)
    {
        int usual = standing >= Many ? DenseRings : NearRings;
        int rings = made >= CreationPace.Nearest ? 0 : usual;
        return RuleLog.Decision("ArrivalRules.NearIsThere", knowsAll && firstRing > rings);
    }

    /// <param name="waited">Seconds since the loading screen came up.</param>
    /// <param name="ground">Is the ground around the place loaded, and every object near the spot created?</param>
    /// <param name="everythingKnown">This PC is the server, or the server said that it has sent everything.</param>
    /// <param name="quietFor">Seconds since the last new object near the place.</param>
    internal static bool MayEnd(double waited, bool ground, bool everythingKnown, double quietFor)
    {
        bool may = ground && (everythingKnown ? waited > Shortest : waited > ShortestUnasked && quietFor > Quiet);
        if (RuleLog.Due("ArrivalRules.MayEnd", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalRules.MayEnd", RuleLog.DetailSeconds, $"ArrivalRules.MayEnd: waited {waited:0.0}s, " +
                                                                        $"ground={ground}, known={everythingKnown}, " +
                                                                        $"quiet {quietFor:0.0}s, returns {may}");
        }

        return may;
    }
}
