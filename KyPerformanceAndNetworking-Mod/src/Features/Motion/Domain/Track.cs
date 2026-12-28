// Track.cs - Where a figure was at any time between its last messages (MOT-02, MOT-03).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     Where a figure was at any time between its last messages (MOT-02). Its speed at both ends makes the way round.
///     Behind the last message it goes on for a moment with fading speed and then stops (MOT-03).
/// </summary>
/// <typeparam name="T">How the engine describes a turn.</typeparam>
internal sealed class Track<T>
{
    // after a gap of so many usual ones it begins again
    private const double LongGap = 3d;
    
    /// <summary>So long it goes on without news.</summary>
    internal const double GuessSeconds = 0.15d;

    private const int Most = 40;
    private const double OldSeconds = 1d;

    // over a longer time the speeds at the ends say nothing about the way
    private const double RoundSeconds = 0.6d;
    private readonly List<(double Time, Spot Place, Spot Speed, T Turn)> _known = new();

    internal int Count => _known.Count;

    /// <summary>The time of the last message; without one far in the past.</summary>
    internal double Newest => _known.Count == 0 ? double.NegativeInfinity : _known[_known.Count - 1].Time;

    /// <summary>A message arrived. Expected outcome: nothing for one that is older than the last.</summary>
    /// <param name="time">When it was sent.</param>
    /// <param name="place">Where the figure was.</param>
    /// <param name="speed">Its speed there.</param>
    /// <param name="turn">How it was turned.</param>
    /// <param name="gap">The usual time between two messages.</param>
    internal void Add(double time, Spot place, Spot speed, T turn, double gap)
    {
        if (time > Newest)
        {
            if (_known.Count > 0 && time - Newest > gap * LongGap)
            {
                // it stood still in between: nobody tells that, so it starts to move only now
                (double Time, Spot Place, Spot Speed, T Turn) last = _known[_known.Count - 1];
                _known.Add((time - gap, last.Place, default, last.Turn));
            }

            _known.Add((time, place, speed, turn));
            if (_known.Count > Most)
            {
                _known.RemoveAt(0);
            }
        }

        if (RuleLog.Due("Track.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Track.Add", RuleLog.DetailSeconds, $"Track.Add: {_known.Count} message(s) known");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"Track.Clear: {_known.Count} message(s)");
        _known.Clear();
    }

    /// <summary>
    ///     Where was it at this time? The turn lies between two known ones; the share says how far. Ask only when
    ///     something is known.
    /// </summary>
    internal (Spot Place, float Speed, T From, T To, float Share) At(double time)
    {
        while (_known.Count > 2 && _known[1].Time < time - OldSeconds)
        {
            _known.RemoveAt(0);
        }

        int next = _known.FindIndex(one => one.Time > time);
        (Spot Place, float Speed, T From, T To, float Share) result;
        if (next < 0)
        {
            result = Guess(_known[_known.Count - 1], time);
        }
        else if (next == 0)
        {
            result = (_known[0].Place, 0f, _known[0].Turn, _known[0].Turn, 0f);
        }
        else
        {
            result = Between(_known[next - 1], _known[next], time);
        }

        if (RuleLog.Due("Track.At", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Track.At", RuleLog.DetailSeconds, $"Track.At: message {next} of {_known.Count}, speed " +
                                                             $"{result.Speed:0.0}");
        }

        return result;
    }

    private static (Spot Place, float Speed, T From, T To, float Share) Guess(
        (double Time, Spot Place, Spot Speed, T Turn) last, double time)
    {
        double ahead = Math.Min(time - last.Time, GuessSeconds);
        double way = ahead - ahead * ahead / (2d * GuessSeconds);
        float speed = last.Speed.Length * (float)(1d - ahead / GuessSeconds);
        if (RuleLog.Due("Track.Guess", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Track.Guess", RuleLog.DetailSeconds, $"Track.Guess: {ahead:0.000}s ahead");
        }

        return (last.Place + last.Speed * (float)way, speed, last.Turn, last.Turn, 0f);
    }

    private static (Spot Place, float Speed, T From, T To, float Share) Between(
        (double Time, Spot Place, Spot Speed, T Turn) from, (double Time, Spot Place, Spot Speed, T Turn) to,
        double time)
    {
        double length = to.Time - from.Time;
        float share = (float)((time - from.Time) / length);
        Spot way = to.Place - from.Place;
        float span = (float)length;

        // speeds that do not fit the way would make a loop: a push, a wall, a jump down
        float most = way.Length * 1.5f + 0.05f;
        bool round = length <= RoundSeconds && (from.Speed * span - way).Length <= most &&
                     (to.Speed * span - way).Length <= most;
        Spot place = round
            ? Curve(from.Place, from.Speed * span, to.Place, to.Speed * span, share)
            : from.Place + way * share;
        if (RuleLog.Due("Track.Between", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Track.Between", RuleLog.DetailSeconds, $"Track.Between: share {share:0.00} of " +
                                                                  $"{length:0.000}s, round={round}");
        }

        return (place, way.Length / span, from.Turn, to.Turn, share);
    }

    private static Spot Curve(Spot start, Spot leave, Spot end, Spot arrive, float share)
    {
        float two = share * share;
        float three = two * share;
        Spot place = start * (2f * three - 3f * two + 1f) + leave * (three - 2f * two + share) +
                     end * (3f * two - 2f * three) + arrive * (three - two);
        if (RuleLog.Due("Track.Curve", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Track.Curve", RuleLog.DetailSeconds, $"Track.Curve: share {share:0.00}");
        }

        return place;
    }
}
