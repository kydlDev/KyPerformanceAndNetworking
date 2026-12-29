// FrameBudget.cs - One amount of time per frame for all work that can wait, so it never adds up in one frame (FND-02).

using System;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     One amount of time per frame for all work that can wait (FND-02). It grows slowly while the frames come evenly
///     and shrinks at once after a late one. "Late" is measured against the usual frame of this PC, not against the
///     screen: a PC that always runs at 40 frames a second is not late in every frame.
/// </summary>
internal sealed class FrameBudget
{
    internal const double MostMs = 6d;
    internal const double LeastMs = 1.5d;
    internal const double LoadingMs = 120d;

    /// <summary>Frames after a freeze that hand out only the least.</summary>
    internal const int RestFrames = 3;

    /// <summary>After so many freezes in a row that is how long a frame takes now.</summary>
    internal const int FreezesInARow = 10;

    // so many frames in a row may do nothing at all
    private const int EmptyFrames = 2;
    private const double EmptyFactor = 2d;
    private const double LateFactor = 1.25d;
    private const double FreezeFactor = 2.5d;
    private const double GrowMs = 0.1d;
    private const double ShrinkFactor = 0.7d;
    private const double UsualWeight = 0.05d;
    private const double MediumPart = 0.6d;
    private const double LowPart = 0.4d;

    // so that nothing stands still for ever
    private const double HighLeastMs = 1d;
    private const double MediumLeastMs = 0.5d;
    private const double LowLeastMs = 0.25d;

    private int _freezes;
    private int _long;
    private int _rest;
    private double _share = LeastMs;
    private double _spent;

    /// <summary>The usual length of a frame on this PC, in milliseconds; 0 before the first one.</summary>
    internal double UsualFrameMs { get; private set; }

    /// <summary>All the time this frame has for work that can wait.</summary>
    internal double TotalMs { get; private set; } = LeastMs;

    // many in a row are no freezes: the game has become that slow
    private bool IsFreeze(bool tooLong)
    {
        _freezes = tooLong ? _freezes + 1 : 0;
        return RuleLog.Decision("FrameBudget.IsFreeze", tooLong && _freezes <= FreezesInARow);
    }

    /// <summary>A new frame starts. Expected outcome: its amount of time in <see cref="TotalMs" />.</summary>
    /// <param name="lastFrameMs">How long the frame before took.</param>
    /// <param name="loading">Is a loading screen up? Then nobody sees a long frame.</param>
    internal void Open(double lastFrameMs, bool loading)
    {
        double usual = UsualFrameMs > 0d ? UsualFrameMs : lastFrameMs;
        _long = !loading && lastFrameMs > usual * EmptyFactor ? _long + 1 : 0;
        bool freeze = IsFreeze(lastFrameMs > usual * FreezeFactor);
        bool late = lastFrameMs > usual * LateFactor;
        _rest = freeze ? RestFrames : Math.Max(0, _rest - 1);
        _share = late ? Math.Max(LeastMs, _share * ShrinkFactor) : Math.Min(MostMs, _share + GrowMs);

        // a freeze says nothing about the usual frame
        UsualFrameMs = freeze ? usual : usual + (lastFrameMs - usual) * UsualWeight;
        double inPlay = _rest > 0 ? LeastMs : _share;
        TotalMs = loading ? LoadingMs : inPlay;
        _spent = 0d;
        if (RuleLog.Due("FrameBudget.Open", RuleLog.StatusSeconds))
        {
            RuleLog.Every("FrameBudget.Open", RuleLog.StatusSeconds,
                $"FrameBudget.Open: last frame={lastFrameMs:0.0}ms, usual={UsualFrameMs:0.0}ms, late={late}, " +
                $"loading={loading} -> {TotalMs:0.0}ms");
        }
    }

    /// <summary>
    ///     How long one kind of work may take now. Expected outcome: its part of what is left, never less than its
    ///     least, and never more than it asks for. Nothing at all right after a frame of twice the usual length.
    /// </summary>
    /// <param name="priority">How early it gets its part.</param>
    /// <param name="wantedMs">The most it can use.</param>
    /// <param name="overdue">Is its deadline over? Then it gets all it asks for.</param>
    internal double Grant(WorkPriority priority, double wantedMs, bool overdue)
    {
        double left = Math.Max(0d, TotalMs - _spent);
        double granted = priority switch
        {
            WorkPriority.High => Math.Max(HighLeastMs, left),
            WorkPriority.Medium => Math.Max(MediumLeastMs, left * MediumPart),
            _ => Math.Max(LowLeastMs, left * LowPart)
        };
        bool nothing = _long > 0 && _long <= EmptyFrames;
        granted = nothing ? 0d : Math.Min(wantedMs, granted);
        granted = overdue ? wantedMs : granted;
        if (RuleLog.Due("FrameBudget.Grant", RuleLog.StatusSeconds))
        {
            RuleLog.Every("FrameBudget.Grant", RuleLog.StatusSeconds,
                $"FrameBudget.Grant: {priority}, wanted={wantedMs:0.0}ms, left={left:0.0}ms, overdue={overdue} -> " +
                $"{granted:0.00}ms");
        }

        return granted;
    }

    /// <summary>Work was done in this frame. Expected outcome: all the time spent in it so far.</summary>
    internal double Spend(double spentMs)
    {
        _spent += Math.Max(0d, spentMs);
        if (RuleLog.Due("FrameBudget.Spend", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameBudget.Spend", RuleLog.DetailSeconds,
                $"FrameBudget.Spend: {spentMs:0.00}ms, together {_spent:0.00} of {TotalMs:0.0}ms");
        }

        return _spent;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"FrameBudget.Clear: usual frame was {UsualFrameMs:0.0}ms");
        _rest = 0;
        _long = 0;
        _freezes = 0;
        _share = LeastMs;
        _spent = 0d;
        UsualFrameMs = 0d;
        TotalMs = LeastMs;
    }
}
