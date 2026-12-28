// HearingRules.cs - Can a sound be heard from here? (SIM-20)

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>Can a sound be heard from here (SIM-20)?</summary>
internal static class HearingRules
{
    private const float SilentBeyond = 1.15f;
    private const float HeardWithin = 1.05f;

    /// <summary>So many equal sounds play at most, the nearest ones.</summary>
    internal const int MostEqual = 16;

    // one that paused must come so much nearer before it plays again
    private const int ComesBack = 4;

    /// <summary>
    ///     Expected outcome: whether the sound should pause now. Between both limits it stays as it is, so that a step
    ///     to and fro does not switch it all the time.
    /// </summary>
    internal static bool Pauses(float distance, float reach, bool paused)
    {
        return RuleLog.Decision("HearingRules.Pauses", distance > reach * (paused ? HeardWithin : SilentBeyond));
    }

    /// <summary>
    ///     Is it one too many of its kind? A thousand equal torches sound no louder than the sixteen right beside him,
    ///     but the sound card has room for some dozens, and the engine works on all of them.
    /// </summary>
    /// <param name="rank">How many equal ones are nearer.</param>
    /// <param name="paused">Does it pause already?</param>
    internal static bool IsOneTooMany(int rank, bool paused)
    {
        return RuleLog.Decision("HearingRules.IsOneTooMany", rank >= (paused ? MostEqual - ComesBack : MostEqual));
    }

    /// <summary>
    ///     Has the game itself turned it down to nothing? It does that with most of many equal sounds, but lets them
    ///     play on. As soon as the game wants to hear it again it goes on, and the game fades it in as before.
    /// </summary>
    /// <param name="turnedDown">Does the game want it to be silent?</param>
    /// <param name="volume">What is left of its volume, 0 to 1.</param>
    internal static bool IsSilenced(bool turnedDown, float volume)
    {
        return RuleLog.Decision("HearingRules.IsSilenced", turnedDown && volume <= 0f);
    }
}
