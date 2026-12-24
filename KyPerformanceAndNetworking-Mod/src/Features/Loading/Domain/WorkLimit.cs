// WorkLimit.cs - How much removing and preparing one run may do, in play and behind a loading screen (STR-03, STR-07).

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     How much removing and preparing one run may do, in play and behind a loading screen (STR-03, STR-07).
/// </summary>
internal static class WorkLimit
{
    // the engine does the larger part of a removal after the frame, so the number is limited too
    internal const int MostRemovedInPlay = 100;
    internal const int MostRemovedLoading = 2000;

    /// <summary>The most milliseconds a run may ask the frame for.</summary>
    internal const double PlayMs = 2d;

    internal const double LoadingMs = 25d;

    /// <summary>May one more object be removed in this run?</summary>
    internal static bool MayRemove(int removed, double spentMs, double budgetMs, bool loading)
    {
        int most = loading ? MostRemovedLoading : MostRemovedInPlay;
        bool more = removed == 0 || (removed < most && spentMs < budgetMs);
        if (RuleLog.Due("WorkLimit.MayRemove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorkLimit.MayRemove", RuleLog.DetailSeconds,
                $"WorkLimit.MayRemove: removed={removed}, spent={spentMs:0.00}ms, loading={loading} -> {more}");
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
