// PieceRest.cs - May a building piece sleep, and until when? (SIM-27)

using System;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     May a building piece sleep, and until when (SIM-27)? A finished wall gives the same answer in every check. It
///     sleeps until something near it changes, and for safety never longer than a while.
/// </summary>
internal static class PieceRest
{
    // pieces of one house are not all due in the same second
    private const int Spread = 0x1F;
    
    private const float Percent = 0.01f;
    // things that are no building pieces, like a rock below, wake nobody
    private const float UsualSeconds = 5f;
    private const float MostSeconds = 120f;

    // so many checks a second are no burden
    private const float ChecksPerSecond = 1000f;

    // the game does not check a new piece at all in this time
    private const float NewSeconds = 31f;

    /// <summary>
    ///     The longest sleep. When all pieces of a very large base wake up every five seconds, they are never done:
    ///     100,000 took 2 ms of every frame, and still 1.8 ms when each slept for 50 s (2026-12-27).
    /// </summary>
    /// <param name="pieces">How many pieces there are.</param>
    /// <param name="id">Of this piece, so that not all wake up together.</param>
    internal static float Longest(int pieces, int id)
    {
        float seconds = pieces / ChecksPerSecond;
        float limited = seconds < UsualSeconds ? UsualSeconds : Math.Min(MostSeconds, seconds);
        return RuleLog.Decision("PieceRest.Longest", limited * (1f - (id & Spread) * Percent));
    }

    /// <summary>
    ///     Support that changes by less than this matters to nobody: a hundredth of what a piece needs to stay up. It
    ///     comes nearer to its last value in ever smaller steps, and each of them woke the neighbours.
    /// </summary>
    internal static float Tolerance(float least)
    {
        return RuleLog.Decision("PieceRest.Tolerance", least * Percent);
    }

    /// <summary>Was the last check one that will come out the same again?</summary>
    /// <param name="supportBefore">What held it up before the check.</param>
    /// <param name="supportAfter">What holds it up now.</param>
    /// <param name="age">Seconds since it appeared.</param>
    /// <param name="wearing">Does rain, ash, fire or snow work on it, or is it about to fall?</param>
    /// <param name="tolerance">A smaller change of support does not matter.</param>
    internal static bool MaySleep(float supportBefore, float supportAfter, float age, bool wearing,
        float tolerance = 0f)
    {
        bool result = Math.Abs(supportBefore - supportAfter) <= tolerance && age > NewSeconds && !wearing;
        return RuleLog.Decision("PieceRest.MaySleep", result);
    }

    /// <summary>
    ///     The time a piece is told for its look at the roof. Expected outcome: the same as from all the checks it
    ///     slept through.
    /// </summary>
    /// <param name="perCheck">What it is told in one check.</param>
    /// <param name="slept">Seconds it slept.</param>
    /// <param name="roundSeconds">Seconds from one check to the next.</param>
    internal static float RoofSeconds(float perCheck, float slept, double roundSeconds)
    {
        double missed = roundSeconds > 0d ? slept / roundSeconds : 0d;
        return RuleLog.Decision("PieceRest.RoofSeconds", perCheck * (float)(1d + missed));
    }
}
