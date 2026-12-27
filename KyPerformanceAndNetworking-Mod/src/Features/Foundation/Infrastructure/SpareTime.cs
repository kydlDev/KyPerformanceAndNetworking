// SpareTime.cs - The frame budget of the running game, shared by all features (FND-02).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>The frame budget of the running game, shared by all features (FND-02).</summary>
internal static class SpareTime
{
    private const double MsPerSecond = 1000d;

    // with less than this in all, the last frames came late
    private const double TightMs = 2d;
    private static readonly FrameBudget Budget = new();
    private static int _frame = -1;

    /// <summary>
    ///     Is a black screen up? Then a frame may take much longer. Never on a dedicated server: it has no player and
    ///     no screen, but everybody notices its long frames.
    /// </summary>
    internal static bool Loading =>
        (ZNet.instance == null || !ZNet.instance.IsDedicated()) &&
        (Player.m_localPlayer == null || Player.m_localPlayer.IsTeleporting());

    /// <summary>The usual length of a frame on this PC now, in milliseconds.</summary>
    internal static double UsualFrameMs => Budget.UsualFrameMs;

    /// <summary>Did the last frames of this PC come late?</summary>
    internal static bool Tight => Budget.TotalMs < TightMs;

    /// <summary>How many milliseconds one kind of work may take now.</summary>
    internal static double Grant(WorkPriority priority, double wantedMs, bool overdue)
    {
        if (_frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            Budget.Open(Time.unscaledDeltaTime * MsPerSecond, Loading);
        }

        double granted = Budget.Grant(priority, wantedMs, overdue);
        if (RuleLog.Due("SpareTime.Grant", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpareTime.Grant", RuleLog.DetailSeconds,
                $"SpareTime.Grant: frame {_frame}, {priority} -> {granted:0.00}ms");
        }

        return granted;
    }

    internal static void Spend(double spentMs)
    {
        Budget.Spend(spentMs);

        if (RuleLog.Due("SpareTime.Spend", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SpareTime.Spend", RuleLog.DetailSeconds, $"SpareTime.Spend: {spentMs:0.00} ms");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SpareTime.Forget: usual frame was {Budget.UsualFrameMs:0.0}ms");
        _frame = -1;
        Budget.Clear();
    }

    internal static string Text()
    {
        string result = $"usual frame {Budget.UsualFrameMs:0.0} ms, spare time " + $"{Budget.TotalMs:0.0} ms";
        return RuleLog.Decision("SpareTime.Text", result);
    }
}
