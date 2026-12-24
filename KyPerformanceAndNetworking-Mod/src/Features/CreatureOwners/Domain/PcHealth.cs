// PcHealth.cs - Does a player's PC keep up? (OWN-09)

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     Does a player's PC keep up (OWN-09)? A fast line with a frozen game still freezes creatures. Pauses are counted
///     over a minute. When it does not help to take creatures away, they were not the cause and he keeps them.
/// </summary>
internal sealed class PcHealth
{
    /// <summary>So many pauses in a minute mark a player.</summary>
    internal const int ManyPauses = 6;

    /// <summary>The first minute after joining does not count.</summary>
    internal const double Joining = 60d;

    /// <summary>After so long without many pauses he is healthy again.</summary>
    internal const double CleanSeconds = 300d;

    /// <summary>After so long the creatures were not the cause.</summary>
    internal const double GiveUpSeconds = 60d;

    /// <summary>What a struggling PC costs, in milliseconds.</summary>
    internal const double StruggleCosts = 150d;

    private const double Minute = 60d;

    // up to 30 frames a second nobody notices who runs a creature
    private const double UsualMs = 33d;

    private readonly double _joined;
    private readonly Queue<(double At, int Pauses)> _pauses = new();
    private double _frameMs;
    private double _lastBad = double.NegativeInfinity;
    private double _since = double.NaN;

    internal PcHealth(double now)
    {
        _joined = now;
        RuleLog.Verbose($"PcHealth: from {now:0}s on");
    }

    /// <summary>Is he marked?</summary>
    internal bool Struggles => !double.IsNaN(_since);

    /// <param name="now">Seconds.</param>
    /// <param name="frameMs">His usual frame, in milliseconds.</param>
    /// <param name="pauses">Frames of a third of a second and more since the last report.</param>
    internal void Report(double now, double frameMs, int pauses)
    {
        _frameMs = frameMs;
        if (now - _joined > Joining)
        {
            _pauses.Enqueue((now, pauses));
        }

        while (_pauses.Count > 0 && now - _pauses.Peek().At > Minute)
        {
            _pauses.Dequeue();
        }

        if (_pauses.Sum(one => one.Pauses) >= ManyPauses)
        {
            _lastBad = now;
            _since = Struggles ? _since : now;
        }
        else if (now - _lastBad > CleanSeconds)
        {
            _since = double.NaN;
        }
        else
        {
            // not bad now, but not clean for long enough either
        }

        if (RuleLog.Due("PcHealth.Report", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PcHealth.Report", RuleLog.DetailSeconds, $"PcHealth.Report: frame {frameMs:0}ms, {pauses} " +
                                                                    $"pause(s), struggles={Struggles}");
        }
    }

    /// <summary>What it costs that he runs a creature, in milliseconds.</summary>
    internal double Penalty(double now)
    {
        double struggle = Struggles && now - _since < GiveUpSeconds ? StruggleCosts : 0d;
        double result = Math.Max(0d, _frameMs - UsualMs) + struggle;
        return RuleLog.Decision("PcHealth.Penalty", result);
    }
}
