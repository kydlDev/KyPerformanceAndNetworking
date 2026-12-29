// LineEstimate.cs - What one player's connection can carry, from its last readings (NET-03).

using System;
using System.Linq;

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

    // delay above the lowest one: below the first it is the usual up and down, above the second a queue has built up
    private const int UsualMs = 25;
    private const int QueueingMs = 60;
    private const float GoodQuality = 0.9f;
    private const double Grow = 1.25d;

    // all of the last turn had arrived before the next one: the window was the only limit
    private const double GrowEmpty = 2d;

    // the time between two turns, in which nothing new is handed to the line
    private const double TurnGapMs = 60d;
    private const double MsPerSecond = 1000d;

    // so much more than the line carried so far may be tried
    private const double SpareWindow = 1.1d;
    private const double Shrink = 0.75d;
    private const double ShrinkGently = 0.9d;

    // a delay that goes up and down is no queue, one that stays for all of these readings is
    private const int Recent = 4;
    private readonly int[] _recent = new int[Recent];
    private int _direction;
    private bool _empty;
    private bool _full;
    private int _lowestBefore = int.MaxValue;
    private int _lowestNow = int.MaxValue;
    private double _periodEnds = double.NegativeInfinity;
    private double _readAt = double.NegativeInfinity;
    private int _readings;
    private int _rise;

    /// <summary>Bytes that may be on their way to the player.</summary>
    internal int Window { get; private set; } = SendRules.GameWindow;

    /// <summary>The window never gets larger than this: more than Steam lets wait would be refused by it.</summary>
    internal int Largest { get; set; } = SendRules.SteamWindow;

    /// <summary>Was Steam asked for a larger buffer?</summary>
    internal bool RoomAsked { get; set; }

    internal int LowestPing => Math.Min(_lowestBefore, _lowestNow);

    /// <summary>Did the last reading show a queue, more delay or lost data?</summary>
    internal bool Trouble { get; private set; }

    /// <summary>Was the window the limit before the last reading, so that more was waiting?</summary>
    internal bool Wanted { get; private set; }

    /// <summary>Bytes per second this player may use; 0 = nobody has said yet.</summary>
    internal double Share { get; set; }

    /// <summary>The speed the connection was set to; 0 = the game's own.</summary>
    internal int Rate { get; set; }

    /// <summary>Bytes per second that really go out; set it before a reading.</summary>
    internal float Sending { get; set; }

    // a line that carries no more than before gets no larger window: the data would only wait
    private bool Carries => Window <= Sending * (LowestPing + TurnGapMs) / MsPerSecond * SpareWindow;

    /// <summary>
    ///     More was waiting than the window let through, so it was the limit. Packed records never fill it by their own
    ///     size: the window stayed at the game's ten kilobytes while a city waited (2026-12-27).
    /// </summary>
    internal void WasFull()
    {
        _full = true;
        if (RuleLog.Due("LineEstimate.WasFull", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.WasFull", RuleLog.DetailSeconds, $"LineEstimate.WasFull: window {Window} B");
        }
    }

    /// <summary>
    ///     He is behind a loading screen: the window begins large. A line in trouble keeps its own, and a line that
    ///     cannot carry it shrinks by the next readings as always.
    /// </summary>
    internal void Hurry()
    {
        Window = Trouble ? Window : Math.Max(Window, SendRules.ArrivalWindow);
        RuleLog.Verbose($"LineEstimate.Hurry: window {Window} B, trouble={Trouble}");
    }

    internal bool IsDue(double now)
    {
        return RuleLog.Decision("LineEstimate.IsDue", now >= _readAt);
    }

    // the lowest delay of two periods, and how far the last ones are above it
    private void Note(double now, int ping)
    {
        if (now >= _periodEnds)
        {
            _lowestBefore = _lowestNow;
            _lowestNow = ping;
            _periodEnds = now + PeriodSeconds;
        }

        _lowestNow = Math.Min(_lowestNow, ping);
        _recent[_readings % Recent] = ping;
        _readings++;
        _rise = _readings < Recent ? 0 : _recent.Min() - LowestPing;

        if (RuleLog.Due("LineEstimate.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Note", RuleLog.DetailSeconds, $"LineEstimate.Note: ping={ping}ms, " +
                                                                      $"lowest={LowestPing}ms, above={_rise}ms");
        }
    }

    /// <summary>A new reading. Expected outcome: the window after it.</summary>
    /// <param name="now">Seconds.</param>
    /// <param name="ping">The delay there and back, in milliseconds.</param>
    /// <param name="quality">The share of the data that arrives, 0 to 1.</param>
    /// <param name="queueMs">How long new data would wait before it leaves this PC.</param>
    internal int Read(double now, int ping, float quality, double queueMs)
    {
        _readAt = now + ReadSeconds;
        Note(now, ping);
        Trouble = quality < GoodQuality || queueMs > LongWait || _rise > QueueingMs;
        Wanted = _full;
        _full = false;
        int direction = Direction(queueMs);
        double less = Trouble ? Shrink : ShrinkGently;
        double more = _empty ? GrowEmpty : Grow;
        double factor = direction > 0 ? more : less;
        _empty = false;
        bool change = direction != 0 && direction == _direction;
        Window = change
            ? (int)Math.Min(Largest, Math.Max(SendRules.GameWindow, Window * factor))
            : Window;

        // the effect of a change has to show before the next one
        _direction = change ? 0 : direction;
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
    /// <param name="real">The bytes that wait.</param>
    /// <param name="extra">
    ///     So much larger than the game's own the next packet may be; then the answer can be below zero.
    /// </param>
    internal int Reported(int real, int extra = 0)
    {
        _empty = _empty || real == 0;
        int reported = Math.Max(-extra, real - (Window - SendRules.GameWindow));
        _full = _full || reported > SendRules.GameWindow - SendRules.LeastRoom;
        if (RuleLog.Due("LineEstimate.Reported", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Reported", RuleLog.DetailSeconds,
                $"LineEstimate.Reported: real={real}B, window={Window}B -> {reported}B");
        }

        return reported;
    }

    private int Direction(double queueMs)
    {
        bool more = Wanted && (Carries || _empty);
        int up = more && _rise <= UsualMs && queueMs < ShortWait ? 1 : 0;
        int direction = Trouble || _rise > UsualMs ? -1 : up;
        if (RuleLog.Due("LineEstimate.Direction", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LineEstimate.Direction", RuleLog.DetailSeconds, $"LineEstimate.Direction: {direction}");
        }

        return direction;
    }
}
