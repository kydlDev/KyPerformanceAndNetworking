// MarkerSlide.cs - Where to draw a player's marker on the map between two messages (MOT-08).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Where to draw a player's marker on the map between two messages (MOT-08). It slides in the time that lies
///     between the messages, so it moves evenly and is at most one message late. A teleport is a jump.
/// </summary>
internal sealed class MarkerSlide
{
    /// <summary>Nobody runs or sails that far, in metres, between two messages.</summary>
    internal const float Jump = 120f;

    private const double Shortest = 0.15d;
    private const double Longest = 2d;
    private const double Late = 1.3d;
    private const double Learn = 0.3d;

    private double _begins = double.NegativeInfinity;
    private double _gap;
    private double _lasts = Longest;
    private (float East, float North) _from;
    private (float East, float North) _to;

    /// <summary>A place came in.</summary>
    internal void Heard(float east, float north, double now)
    {
        (float atEast, float atNorth) = At(now);
        bool jumps = double.IsNegativeInfinity(_begins) || Math.Abs(east - _to.East) > Jump ||
                     Math.Abs(north - _to.North) > Jump;
        // the first message has no gap before it, the second one is the first to tell
        double gap = double.IsNegativeInfinity(_begins) ? 0d : Math.Min(Longest, now - _begins);
        _gap = _gap <= 0d ? gap : _gap + (gap - _gap) * Learn;
        _lasts = Math.Min(Longest, Math.Max(Shortest, _gap * Late));
        _from = jumps ? (east, north) : (atEast, atNorth);
        _to = (east, north);
        _begins = now;
        if (RuleLog.Due("MarkerSlide.Heard", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MarkerSlide.Heard", RuleLog.DetailSeconds, $"MarkerSlide.Heard: {east:0}/{north:0}, " +
                $"jumps={jumps}, slides {_lasts:0.0}s");
        }
    }

    internal (float East, float North) At(double now)
    {
        float part = double.IsNegativeInfinity(_begins)
            ? 1f
            : (float)Math.Min(1d, Math.Max(0d, (now - _begins) / _lasts));
        if (RuleLog.Due("MarkerSlide.At", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MarkerSlide.At", RuleLog.DetailSeconds, $"MarkerSlide.At: part {part:0.00}");
        }

        return (_from.East + (_to.East - _from.East) * part, _from.North + (_to.North - _from.North) * part);
    }
}
