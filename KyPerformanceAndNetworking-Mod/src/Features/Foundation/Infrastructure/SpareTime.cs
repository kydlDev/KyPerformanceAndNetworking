// SpareTime.cs - The frame budget of the running game, shared by all features (FND-02).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>The frame budget of the running game, shared by all features (FND-02).</summary>
internal static class SpareTime
{
    private const double MsPerSecond = 1000d;
    private static readonly FrameBudget Budget = new();
    private static int _frame = -1;

    /// <summary>Is a black screen up? Then a frame may take much longer.</summary>
    internal static bool Loading => Player.m_localPlayer == null || Player.m_localPlayer.IsTeleporting();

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

    internal static void Spend(double spentMs) => Budget.Spend(spentMs);

    internal static void Forget()
    {
        ModLog.Verbose($"SpareTime.Forget: usual frame was {Budget.UsualFrameMs:0.0}ms");
        _frame = -1;
        Budget.Clear();
    }

    internal static string Text() => $"usual frame {Budget.UsualFrameMs:0.0} ms, spare time {Budget.TotalMs:0.0} ms";
}
