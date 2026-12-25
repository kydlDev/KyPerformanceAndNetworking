// PieceRest.cs - May a building piece sleep, and until when? (SIM-27)

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     May a building piece sleep, and until when (SIM-27)? A finished wall gives the same answer in every check. It
///     sleeps until something near it changes, and for safety never longer than a few seconds.
/// </summary>
internal static class PieceRest
{
    /// <summary>The longest sleep. Things that are no building pieces, like a rock below, wake nobody.</summary>
    internal const float LongestSeconds = 5f;

    // the game does not check a new piece at all in this time
    private const float NewSeconds = 31f;

    /// <summary>Was the last check one that will come out the same again?</summary>
    /// <param name="supportBefore">What held it up before the check.</param>
    /// <param name="supportAfter">What holds it up now.</param>
    /// <param name="age">Seconds since it appeared.</param>
    /// <param name="wearing">Does rain, ash, fire or snow work on it, or is it about to fall?</param>
    internal static bool MaySleep(float supportBefore, float supportAfter, float age, bool wearing)
    {
        bool result = supportBefore.Equals(supportAfter) && age > NewSeconds && !wearing;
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
