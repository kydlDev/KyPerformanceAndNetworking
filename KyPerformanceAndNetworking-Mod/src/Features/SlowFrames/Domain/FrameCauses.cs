// FrameCauses.cs - What made a slow frame, in one line, and what cost the most in a longer time (OWN-10).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.SlowFrames.Domain;

/// <summary>
///     What made a slow frame, in one line, and what cost the most in a longer time (OWN-10). A part of another mod is
///     only blamed when it took a good share of the frame; otherwise the line says that it was the game or the PC.
/// </summary>
internal sealed class FrameCauses
{
    /// <summary>A frame of this length is felt by everybody on the server.</summary>
    internal const double SlowMs = 80d;

    /// <summary>Seconds between two lines, so that a bad minute does not fill the log.</summary>
    internal const double QuietSeconds = 5d;

    internal const double SummarySeconds = 600d;
    private const double Share = 0.2d;
    private const int Named = 3;

    private readonly Dictionary<string, double> _frame = new();
    private readonly Dictionary<string, double> _total = new();
    private double _nextLine;
    private double _since;
    private int _slow;
    private double _worst;

    /// <summary>A part of a mod ran in this frame.</summary>
    internal void Ran(string part, double ms)
    {
        _frame[part] = _frame.TryGetValue(part, out double before) ? before + ms : ms;
        if (RuleLog.Due("FrameCauses.Ran", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FrameCauses.Ran", RuleLog.DetailSeconds, $"FrameCauses.Ran: {part}, {ms:0.00}ms");
        }
    }

    /// <summary>The frame is over. Expected outcome: a line for the log, or null.</summary>
    /// <param name="now">Seconds.</param>
    /// <param name="frameMs">How long it was.</param>
    /// <param name="game">What the game did in it by itself, such as collecting memory; may be empty.</param>
    internal string FrameEnds(double now, double frameMs, IReadOnlyCollection<string> game)
    {
        string line = null;
        foreach (KeyValuePair<string, double> part in _frame)
        {
            _total[part.Key] = _total.TryGetValue(part.Key, out double before) ? before + part.Value : part.Value;
        }

        if (frameMs >= SlowMs)
        {
            _slow++;
            _worst = Math.Max(_worst, frameMs);
            if (now >= _nextLine)
            {
                _nextLine = now + QuietSeconds;
                line = $"Slow frame, {frameMs:0} ms: {Text(frameMs, game)}";
            }
        }

        _frame.Clear();
        return RuleLog.Decision("FrameCauses.FrameEnds", line);
    }

    /// <summary>Expected outcome: every ten minutes a line with the slow frames and the dearest mods.</summary>
    internal string Summary(double now)
    {
        string line = null;
        if (_since <= 0d)
        {
            _since = now;
        }
        else if (now - _since >= SummarySeconds)
        {
            double seconds = now - _since;
            string dearest = string.Join(", ", Dearest(_total).Select(part =>
                $"{part.Key} {part.Value / seconds:0.0} ms per second"));
            line = $"Last {seconds / Units.SecondsPerMinute:0} minutes: {_slow} slow frame(s), the longest " +
                   $"{_worst:0} ms. Mods that cost the most: {(dearest.Length == 0 ? "none" : dearest)}";
            _since = now;
            _total.Clear();
            _slow = 0;
            _worst = 0d;
        }
        else
        {
            // it is not time yet
        }

        return RuleLog.Decision("FrameCauses.Summary", line);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"FrameCauses.Clear: {_slow} slow frame(s), {_total.Count} part(s)");
        _frame.Clear();
        _total.Clear();
        _nextLine = 0d;
        _since = 0d;
        _slow = 0;
        _worst = 0d;
    }

    private string Text(double frameMs, IReadOnlyCollection<string> game)
    {
        var mods = Dearest(_frame).Where(part => part.Value >= frameMs * Share)
            .Select(part => $"{part.Key} {part.Value:0} ms").ToList();
        string known = string.Join(", ", mods.Concat(game));
        string text = known.Length > 0 ? known : "no mod that is watched; the game itself, or this computer was busy";
        RuleLog.Verbose($"FrameCauses.Text: {text}");
        return text;
    }

    private static IEnumerable<KeyValuePair<string, double>> Dearest(Dictionary<string, double> parts)
    {
        RuleLog.Verbose($"FrameCauses.Dearest: {Named} of {parts.Count}");
        return parts.OrderByDescending(part => part.Value).ThenBy(part => part.Key, StringComparer.Ordinal).Take(Named);
    }
}
