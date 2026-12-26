// WorkLimit.cs - How much removing and preparing one run may do, in play and behind a loading screen (STR-03, STR-07).

using System;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How much removing and preparing one run may do, in play and behind a loading screen (STR-03, STR-07).
/// </summary>
internal static class WorkLimit
{
    // the engine does the larger part of a removal after the frame, so the number is limited too
    internal const int MostRemovedInPlay = 100;
    internal const int MostRemovedLoading = 2000;

    /// <summary>
    ///     The most parts of removed objects in one run while playing. A wall has a few, a large ruin or a dungeon room
    ///     hundreds, and the engine takes each of them apart.
    /// </summary>
    internal const int MostPartsInPlay = 1500;

    /// <summary>The most milliseconds a run may ask the frame for.</summary>
    internal const double PlayMs = 2d;

    internal const double LoadingMs = 25d;

    /// <summary>
    ///     So many objects are looked at in one run while playing: that takes about half a millisecond, and a usual
    ///     place is done in two or three runs, a tenth of a second.
    /// </summary>
    internal const int LooksInPlay = 4000;

    /// <summary>How far a run looks through all. Expected outcome: to the end behind a loading screen.</summary>
    internal static int LookUntil(int looked, int count, bool loading)
    {
        return RuleLog.Decision("WorkLimit.LookUntil", loading ? count : Math.Min(count, looked + LooksInPlay));
    }

    /// <summary>May one more object be removed in this run?</summary>
    internal static bool MayRemove(int removed, int parts, double spentMs, double budgetMs, bool loading)
    {
        int most = loading ? MostRemovedLoading : MostRemovedInPlay;
        bool fits = removed < most && (loading || parts < MostPartsInPlay);
        bool more = removed == 0 || (fits && spentMs < budgetMs);
        if (RuleLog.Due("WorkLimit.MayRemove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorkLimit.MayRemove", RuleLog.DetailSeconds,
                $"WorkLimit.MayRemove: removed={removed}, parts={parts}, spent={spentMs:0.00}ms, loading={loading} " +
                $"-> {more}");
        }

        return more;
    }

    /// <summary>May one more zone be made in this run? The game makes one; more only behind a loading screen.</summary>
    internal static bool MayMakeZone(int made, double spentMs, bool loading)
    {
        bool more = made == 0 || (loading && spentMs < LoadingMs);
        if (RuleLog.Due("WorkLimit.MayMakeZone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorkLimit.MayMakeZone", RuleLog.DetailSeconds,
                $"WorkLimit.MayMakeZone: made={made}, spent={spentMs:0.00}ms, loading={loading} -> {more}");
        }

        return more;
    }
}
