// LogReport.cs - Tells once a minute how often a line was left out (FND-18).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.LogLines.Infrastructure;

/// <summary>
///     Tells once a minute, and at the end, how often a line was left out (FND-18). So nothing vanishes: the first line
///     stands in the log in full, and its number follows.
/// </summary>
internal static class LogReport
{
    private const float ReportSeconds = 60f;
    private const int MostShown = 10;
    private static float _next;

    /// <summary>Lines that were left out since the start of the game.</summary>
    internal static long LeftOut { get; private set; }

    internal static void Begin()
    {
        ModLog.Verbose($"LogReport.Begin: {LeftOut} line(s) left out so far");
        RepeatedLog.Begin();
        _next = 0f;
        FeatureBook.Ticked += Round;
    }

    internal static void End()
    {
        ModLog.Verbose($"LogReport.End: {LeftOut} line(s) left out so far");
        FeatureBook.Ticked -= Round;
        Write();
    }

    /// <summary>Writes what was left out since the last time.</summary>
    internal static void Write()
    {
        IReadOnlyList<(int Count, string Line)> news = RepeatedLog.Lines.TakeNews();
        for (int i = 0; i < news.Count; i++)
        {
            LeftOut += news[i].Count;
            if (i < MostShown)
            {
                ModLog.Info($"Came again {news[i].Count} time(s), written only once: {news[i].Line}");
            }
        }

        if (news.Count > MostShown)
        {
            ModLog.Info($"{news.Count - MostShown} other line(s) came again too");
        }

        ModLog.Verbose($"LogReport.Write: {news.Count} kind(s), {LeftOut} line(s) left out so far");
    }

    private static void Round(float now)
    {
        Exception fault = RepeatedLog.Fault;
        if (fault != null)
        {
            ModLog.Warn($"Repeated lines of the log are written again: {fault.GetType().FullName}: {fault.Message}");
            FeatureBook.Fail(LogLinesFeature.Repeated, fault);
        }
        else if (now >= _next)
        {
            _next = now + ReportSeconds;
            Write();
        }
        else
        {
            // not yet
        }

        if (RuleLog.Due("LogReport.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LogReport.Round", RuleLog.DetailSeconds, $"LogReport.Round: next in {_next - now:0}s");
        }
    }
}
