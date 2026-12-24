// LineEstimate.cs - What one player's connection can carry, from its last readings (NET-03).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     What one player's connection can carry, from its last readings (NET-03). The lowest delay counts for two
///     periods, so a changed route is noticed; two readings in a row must agree before anything changes.
/// </summary>
internal sealed class LineEstimate
{
    internal const double ReadSeconds = 0.25d;
    internal const double PeriodSeconds = 30d;
    private int _direction;
    private int _lowestBefore = int.MaxValue;
    private int _lowestNow = int.MaxValue;
    private double _periodEnds = double.NegativeInfinity;
    private double _readAt = double.NegativeInfinity;

    /// <summary>Bytes that may be on their way to the player.</summary>
    internal int Window { get; private set; } = SendRules.GameWindow;

    internal int LowestPing => Math.Min(_lowestBefore, _lowestNow);

    internal bool IsDue(double now) => now >= _readAt;

    /// <summary>A new reading. Expected outcome: the window after it.</summary>
    internal int Read(double now, int ping, float quality)
    {
        _readAt = now + ReadSeconds;
        if (now >= _periodEnds)
        {
            _lowestBefore = _lowestNow;
            _lowestNow = ping;
            _periodEnds = now + PeriodSeconds;
        }

        _lowestNow = Math.Min(_lowestNow, ping);
        int wanted = SendRules.Window(ping, LowestPing, quality);
        int direction = Math.Sign(wanted - Window);
        Window = direction == _direction ? wanted : Window;
        _direction = direction;
        if (RuleLog.Due("LineEstimate.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Read", RuleLog.DetailSeconds,
                $"LineEstimate.Read: ping={ping}ms, lowest={LowestPing}ms, wanted={wanted}B -> {Window}B");
        }

        return Window;
    }

    /// <summary>
    ///     The waiting bytes everybody is told about: what the game's own window would have left. The game then sends
    ///     on by its own rule, and other mods that wait for an empty queue before they send their settings are not kept
    ///     waiting by our larger window.
    /// </summary>
    internal int Reported(int real)
    {
        int reported = Math.Max(0, real - (Window - SendRules.GameWindow));
        if (RuleLog.Due("LineEstimate.Reported", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Reported", RuleLog.DetailSeconds,
                $"LineEstimate.Reported: real={real}B, window={Window}B -> {reported}B");
        }

        return reported;
    }
}
