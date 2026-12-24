// HearingRules.cs - Can a sound be heard from here? (SIM-20)

namespace KyPerformanceAndNetworking.Features.Ambience.Domain;

/// <summary>Can a sound be heard from here (SIM-20)?</summary>
internal static class HearingRules
{
    private const float SilentBeyond = 1.15f;
    private const float HeardWithin = 1.05f;

    /// <summary>
    ///     Expected outcome: whether the sound should pause now. Between both limits it stays as it is, so that a step
    ///     to and fro does not switch it all the time.
    /// </summary>
    internal static bool Pauses(float distance, float reach, bool paused)
    {
        return RuleLog.Decision("HearingRules.Pauses", distance > reach * (paused ? HeardWithin : SilentBeyond));
    }
}
