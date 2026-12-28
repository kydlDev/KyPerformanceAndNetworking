// Governor.cs - Takes a little of the far picture away while the frame rate is too low (FND-10).

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Takes a little of the far picture away while the frame rate is too low (FND-10): one step after some bad
///     seconds, and back only after a much longer good time. A step that did not help is taken back and left out for a
///     while.
/// </summary>
internal sealed class Governor
{
    internal const int BadSeconds = 5;
    internal const int GoodSeconds = 60;

    /// <summary>So long after a step the result is looked at.</summary>
    internal const int TrySeconds = 8;

    internal const double UselessSeconds = 600d;

    // so much shorter must a frame get, otherwise the step was for nothing
    private const double Helps = 0.97d;
    private const double Slow = 1.08d;
    private const double Easy = 0.8d;
    private readonly List<int> _taken = new();
    private readonly List<double> _tried = new();

    private readonly double[] _uselessUntil;
    private int _bad;
    private double _before;
    private int _good;
    private bool _trying;

    /// <param name="steps">How many steps there are; the first is the one nobody sees.</param>
    internal Governor(int steps)
    {
        _uselessUntil = new double[steps];
        RuleLog.Verbose($"Governor: {steps} step(s)");
    }

    /// <summary>The steps that are taken now.</summary>
    internal IReadOnlyList<int> Taken => _taken;

    /// <summary>A second has passed. Expected outcome: true when the steps changed.</summary>
    /// <param name="now">Seconds.</param>
    /// <param name="frameMs">The usual frame of this second.</param>
    /// <param name="wantedMs">The frame the player wants.</param>
    /// <param name="spare">Does screen sync or a limit set the frame rate, so that there is time to spare?</param>
    internal bool Second(double now, double frameMs, double wantedMs, bool spare)
    {
        bool slow = !spare && frameMs > wantedMs * Slow;
        _bad = slow ? _bad + 1 : 0;
        _good = spare || frameMs < wantedMs * Easy ? _good + 1 : 0;
        bool changed = _trying ? Judge(now, frameMs) : Move(now, frameMs);
        if (RuleLog.Due("Governor.Second", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Governor.Second", RuleLog.DetailSeconds, $"Governor.Second: frame {frameMs:0.0}ms, bad " +
                                                                    $"{_bad}, good {_good}, {_taken.Count} step(s)");
        }

        return changed;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"Governor.Clear: {_taken.Count} step(s)");
        _taken.Clear();
        _tried.Clear();
        _trying = false;
        _bad = 0;
        _good = 0;
        Array.Clear(_uselessUntil, 0, _uselessUntil.Length);
    }

    private bool Move(double now, double frameMs)
    {
        int next = Enumerable.Range(0, _uselessUntil.Length)
            .Where(step => !_taken.Contains(step) && _uselessUntil[step] <= now).DefaultIfEmpty(-1).First();
        bool down = _bad >= BadSeconds && next >= 0;
        bool up = !down && _good >= GoodSeconds && _taken.Count > 0;
        if (down)
        {
            _taken.Add(next);
            _tried.Clear();
            _before = frameMs;
            _trying = true;
        }

        if (up)
        {
            _taken.RemoveAt(_taken.Count - 1);
            _good = 0;
        }

        if (RuleLog.Due("Governor.Move", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Governor.Move", RuleLog.DetailSeconds, $"Governor.Move: next step {next}, down={down}, " +
                                                                  $"up={up}");
        }

        return down || up;
    }

    // the first seconds after a step belong to the change itself
    private bool Judge(double now, double frameMs)
    {
        _tried.Add(frameMs);
        bool useless = false;
        if (_tried.Count >= TrySeconds)
        {
            _trying = false;
            _bad = 0;
            useless = _tried.Skip(TrySeconds / Units.Twice).Average() > _before * Helps;
            if (useless)
            {
                _uselessUntil[_taken[_taken.Count - 1]] = now + UselessSeconds;
                _taken.RemoveAt(_taken.Count - 1);
            }
        }

        if (RuleLog.Due("Governor.Judge", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Governor.Judge", RuleLog.DetailSeconds, $"Governor.Judge: {_tried.Count} second(s) tried, " +
                                                                   $"useless={useless}");
        }

        return useless;
    }
}
