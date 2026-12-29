// LineModel.cs - A line with delay, unevenness, loss and a limit, for tests (T-301, T-302).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     A line with delay, unevenness, loss and a limit, for tests (T-301, T-302). The game sends reliable packets in
///     their order: a lost one arrives after it was sent again, and everything behind it waits as well.
/// </summary>
internal sealed class LineModel
{
    private const double PerSecond = 1000d;
    private readonly Random _chance;
    private double _free;
    private double _last;

    /// <param name="delayMs">From one side to the other.</param>
    /// <param name="unevenMs">Up to so much more, another amount for every packet.</param>
    /// <param name="lossPercent">So many of a hundred packets get lost once.</param>
    /// <param name="bytesPerSecond">The limit of the line; 0 = none.</param>
    /// <param name="seed">The same number gives the same line again.</param>
    internal LineModel(double delayMs, double unevenMs, double lossPercent, double bytesPerSecond, int seed)
    {
        (DelayMs, UnevenMs, LossPercent, BytesPerSecond) = (delayMs, unevenMs, lossPercent, bytesPerSecond);
        _chance = new Random(seed);
        RuleLog.Verbose($"LineModel: {delayMs}ms, +{unevenMs}ms, {lossPercent}%, {bytesPerSecond} B/s");
    }

    internal double DelayMs { get; }

    internal double UnevenMs { get; }

    internal double LossPercent { get; }

    internal double BytesPerSecond { get; }

    /// <summary>When does a packet arrive that is sent now? In milliseconds, never before the one before it.</summary>
    internal double ArrivesAt(double nowMs, int bytes)
    {
        _free = Math.Max(_free, nowMs) + (BytesPerSecond > 0d ? bytes / BytesPerSecond * PerSecond : 0d);
        double at = _free + DelayMs + _chance.NextDouble() * UnevenMs;

        // the sender hears of a loss after the way there and back, then it goes the way again
        while (_chance.NextDouble() * 100d < LossPercent)
        {
            at += DelayMs * 2d + UnevenMs;
        }

        _last = Math.Max(_last, at);
        return RuleLog.Decision("LineModel.ArrivesAt", _last);
    }
}
