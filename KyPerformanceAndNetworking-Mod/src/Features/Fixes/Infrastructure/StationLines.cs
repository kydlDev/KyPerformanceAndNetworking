// StationLines.cs - The line from a workbench extension keeps one timer (FIX-32).

using System.Runtime.CompilerServices;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

/// <summary>
///     The line from a workbench extension keeps one timer (FIX-32). While you look at the extension the game moves the
///     line to where it is already, ends its timer and starts a new one, in every frame. Now that happens ten times a
///     second as long as nothing moves.
/// </summary>
internal static class StationLines
{
    private const float Fresh = 0.9f;
    private static ConditionalWeakTable<StationExtension, Line> _lines = new();

    /// <summary>Expected outcome: false while the line lies right and has just got its time.</summary>
    internal static bool Must(StationExtension from, Vector3 to, float seconds, GameObject shown)
    {
        Line line = _lines.GetOrCreateValue(from);
        Vector3 start = from.transform.position;
        bool must = shown == null || line.Start != start || line.End != to ||
                    line.Until - Time.time < seconds * Fresh;
        if (must)
        {
            line.Start = start;
            line.End = to;
            line.Until = Time.time + seconds;
        }

        if (RuleLog.Due("StationLines.Must", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StationLines.Must", RuleLog.DetailSeconds, $"StationLines.Must: {from.name}, returns " +
                $"{must}");
        }

        return must;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"StationLines.Forget: known={_lines != null}");
        _lines = new ConditionalWeakTable<StationExtension, Line>();
    }

    private sealed class Line
    {
        internal Vector3 Start { get; set; }

        internal Vector3 End { get; set; }

        internal float Until { get; set; }
    }
}
