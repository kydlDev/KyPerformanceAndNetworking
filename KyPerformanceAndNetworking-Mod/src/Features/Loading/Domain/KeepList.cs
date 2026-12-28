// KeepList.cs - When is the list of things that went out of reach cleaned? (STR-04, SAV-16)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     When is the list of things that went out of reach cleaned (STR-04, SAV-16)? Waiting until it had doubled kept a
///     base of 117,000 pieces in memory after the player had left it: 476 MB, measured on 2026-12-27.
/// </summary>
internal static class KeepList
{
    /// <summary>So many entries too many do no harm.</summary>
    internal const int Few = 1000;

    /// <summary>Seconds between two times, because it goes through the whole list.</summary>
    internal const float Pause = 2f;

    /// <summary>Expected outcome: true as soon as the list knows far more things than are kept.</summary>
    /// <param name="known">So many things are in the list.</param>
    /// <param name="kept">So many were kept by the last look.</param>
    /// <param name="passed">Seconds since it was cleaned.</param>
    internal static bool IsDue(int known, int kept, float passed)
    {
        return RuleLog.Decision("KeepList.IsDue", known > Few + Units.Twice * kept && passed >= Pause);
    }
}
