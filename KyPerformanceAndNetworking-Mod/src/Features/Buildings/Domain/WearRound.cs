// WearRound.cs - Spreads the checks of all building pieces evenly over one second (SIM-02).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Spreads the checks of all building pieces evenly over one second (SIM-02). The game checks a fixed number per
///     frame, then rests; here each frame gets its share for the time it took.
/// </summary>
internal sealed class WearRound
{
    /// <summary>Seconds in which every piece should be checked once.</summary>
    internal const double RoundSeconds = 1d;

    // so many pieces fit into a round of one second; more take longer, but never more than five
    private const double PiecesPerSecond = 25000d;
    private const double LongestSeconds = 5d;

    /// <summary>The most milliseconds one frame may spend.</summary>
    internal const double FrameBudgetMs = 2d;

    /// <summary>Pieces checked in a frame even when the time is used up, so a round always ends.</summary>
    internal const int Fewest = 10;

    private double _credit;
    private double _startedAt = double.NaN;

    /// <summary>The piece that is next.</summary>
    internal int Index { get; private set; }

    /// <summary>Seconds the last full round took: the real time since a piece was checked before.</summary>
    internal double LastRoundSeconds { get; private set; } = RoundSeconds;

    /// <summary>
    ///     How long a round takes. Nearly all pieces of a huge base sleep, but only asking 117,000 of them every second
    ///     took 2.1 ms of each frame (2026-12-27). The game itself checks at most 100 in a frame, so it needs twenty
    ///     seconds for them.
    /// </summary>
    internal static double SecondsFor(int pieces)
    {
        double seconds = Math.Min(LongestSeconds, Math.Max(RoundSeconds, pieces / PiecesPerSecond));
        return RuleLog.Decision("WearRound.SecondsFor", seconds);
    }

    /// <summary>Is the round already longer than it should be? Then the checks may not wait any more.</summary>
    internal bool IsLate(double now, int pieces = 0)
    {
        return RuleLog.Decision("WearRound.IsLate", now - _startedAt > SecondsFor(pieces));
    }

    /// <summary>
    ///     How many pieces this frame should check. Expected outcome: the share for the frame's length, at most one
    ///     full round.
    /// </summary>
    internal int Share(int pieces, double frameSeconds)
    {
        _credit = Math.Min(pieces, _credit + pieces * frameSeconds / SecondsFor(pieces));
        int share = (int)_credit;
        if (RuleLog.Due("WearRound.Share", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearRound.Share", RuleLog.DetailSeconds,
                $"WearRound.Share: pieces={pieces}, frame={frameSeconds * Units.MsPerSecond:0.0}ms -> {share}, last " +
                $"round={LastRoundSeconds:0.00}s");
        }

        return share;
    }

    /// <summary>
    ///     One piece was checked. Expected outcome: true when the next one starts a new round.
    /// </summary>
    internal bool Advance(int pieces, double now)
    {
        _credit = Math.Max(0d, _credit - 1d);
        Index++;
        bool ended = Index >= pieces;
        if (ended)
        {
            Index = 0;
            LastRoundSeconds = double.IsNaN(_startedAt) ? RoundSeconds : now - _startedAt;
            _startedAt = now;
        }

        if (RuleLog.Due("WearRound.Advance", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearRound.Advance", RuleLog.DetailSeconds,
                $"WearRound.Advance: next={Index} of {pieces}, round ended={ended}");
        }

        return ended;
    }

    /// <summary>
    ///     May the frame go on? The clock is only asked for every tenth piece, because asking costs time too.
    /// </summary>
    internal static bool MayGoOn(int done, double spentMs, double budgetMs)
    {
        bool more = done < Fewest || spentMs < budgetMs;
        if (RuleLog.Due("WearRound.MayGoOn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WearRound.MayGoOn", RuleLog.DetailSeconds,
                $"WearRound.MayGoOn: done={done}, spent={spentMs:0.00}ms -> {more}");
        }

        return more;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"WearRound.Clear: was at piece {Index}");
        _credit = 0d;
        _startedAt = double.NaN;
        Index = 0;
        LastRoundSeconds = RoundSeconds;
    }
}
