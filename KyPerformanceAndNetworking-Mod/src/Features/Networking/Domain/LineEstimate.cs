// LineEstimate.cs - What one player's connection can carry, from its last readings (NET-03).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     What one player's connection can carry, from its last readings (NET-03). The window grows only while it really
///     is the limit and nothing queues, and shrinks when data waits, the delay rises or data is lost. Two readings in a
///     row must agree. The lowest delay counts for two periods, so a changed route is noticed.
/// </summary>
internal sealed class LineEstimate
{
    internal const double ReadSeconds = 0.25d;
    internal const double PeriodSeconds = 30d;

    // milliseconds data may wait in our own queue: below the first there is room, above the second it goes stale
    private const double ShortWait = 10d;
    private const double LongWait = 50d;

    // more delay than this above the lowest one means that a queue has built up somewhere
    private const int QueueingMs = 100;
    private const float GoodQuality = 0.9f;
    private const double Grow = 1.25d;

    // the time between two turns, in which nothing new is handed to the line
    private const double TurnGapMs = 60d;
    private const double MsPerSecond = 1000d;
    private const double Shrink = 0.75d;
    private int _direction;
    private bool _full;
    private int _lowestBefore = int.MaxValue;
    private int _lowestNow = int.MaxValue;
    private double _periodEnds = double.NegativeInfinity;
    private double _readAt = double.NegativeInfinity;

    /// <summary>Bytes that may be on their way to the player.</summary>
    internal int Window { get; private set; } = SendRules.GameWindow;

    internal int LowestPing => Math.Min(_lowestBefore, _lowestNow);

    /// <summary>Did the last reading show a queue, more delay or lost data?</summary>
    internal bool Trouble { get; private set; }

    /// <summary>Was the window the limit before the last reading, so that more was waiting?</summary>
    internal bool Wanted { get; private set; }

    /// <summary>Bytes per second this player may use; 0 = nobody has said yet.</summary>
    internal double Share { get; set; }

    /// <summary>Bytes per second that really go out; set it before a reading.</summary>
    internal float Sending { get; set; }

    internal bool IsDue(double now) => now >= _readAt;

    /// <summary>A new reading. Expected outcome: the window after it.</summary>
    /// <param name="now">Seconds.</param>
    /// <param name="ping">The delay there and back, in milliseconds.</param>
    /// <param name="quality">The share of the data that arrives, 0 to 1.</param>
    /// <param name="queueMs">How long new data would wait before it leaves this PC.</param>
    internal int Read(double now, int ping, float quality, double queueMs)
    {
        _readAt = now + ReadSeconds;
        if (now >= _periodEnds)
        {
            _lowestBefore = _lowestNow;
            _lowestNow = ping;
            _periodEnds = now + PeriodSeconds;
        }

        _lowestNow = Math.Min(_lowestNow, ping);
        Trouble = quality < GoodQuality || queueMs > LongWait || ping - LowestPing > QueueingMs;
        Wanted = _full;
        _full = false;
        int direction = Direction(queueMs);
        double factor = direction > 0 ? Grow : Shrink;
        bool change = direction != 0 && direction == _direction;
        Window = change
            ? (int)Math.Min(SendRules.LargestWindow, Math.Max(SendRules.GameWindow, Window * factor))
            : Window;
        _direction = direction;
        if (RuleLog.Due("LineEstimate.Read", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Read", RuleLog.DetailSeconds,
                $"LineEstimate.Read: ping={ping}ms, lowest={LowestPing}ms, quality={quality:0.00}, " +
                $"queue={queueMs:0}ms, wanted={Wanted}, trouble={Trouble} -> {Window}B");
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
        _full = _full || reported > SendRules.GameWindow - SendRules.LeastRoom;
        if (RuleLog.Due("LineEstimate.Reported", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Reported", RuleLog.DetailSeconds,
                $"LineEstimate.Reported: real={real}B, window={Window}B -> {reported}B");
        }

        return reported;
    }

    // a line that carries no more than before gets no larger window: the data would only wait
    private bool Carries => Window <= Sending * (LowestPing + TurnGapMs) / MsPerSecond * Grow;

    private int Direction(double queueMs)
    {
        int up = Wanted && Carries && queueMs < ShortWait ? 1 : 0;
        int direction = Trouble ? -1 : up;
        if (RuleLog.Due("LineEstimate.Direction", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Direction", RuleLog.DetailSeconds, $"LineEstimate.Direction: {direction}");
        }

        return direction;
    }
}
