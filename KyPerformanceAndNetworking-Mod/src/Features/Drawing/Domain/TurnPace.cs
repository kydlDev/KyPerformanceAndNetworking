// TurnPace.cs - How many of many things are looked at in this frame? (REN-02, 07, 08, 14, BIO-02, BIO-03)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How many of many things are looked at in this frame? All of them once in a fixed time, whatever the frame rate.
///     A fixed number per frame would look at few things several times in one frame, and that costs most where the game
///     runs fastest.
/// </summary>
internal sealed class TurnPace
{
    private readonly int _most;
    private readonly double _seconds;
    private double _owed;

    /// <param name="seconds">Everything has had its turn once in this time.</param>
    /// <param name="most">Never more in one frame, so a slow PC takes longer for one round.</param>
    internal TurnPace(double seconds, int most)
    {
        _seconds = seconds;
        _most = most;
        RuleLog.Verbose($"TurnPace: {seconds:0.0}s for a round, at most {most} per frame");
    }

    /// <summary>Expected outcome: never more than there are, and none left out over the time of a round.</summary>
    /// <param name="count">How many things there are.</param>
    /// <param name="frameSeconds">How long the last frame took.</param>
    internal int Turns(int count, double frameSeconds)
    {
        int limit = Math.Min(count, _most);
        _owed = Math.Min(limit, _owed + count * Math.Max(0d, frameSeconds) / _seconds);
        int turns = (int)_owed;
        _owed -= turns;
        if (RuleLog.Due("TurnPace.Turns", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TurnPace.Turns", RuleLog.DetailSeconds, $"TurnPace.Turns: {count} thing(s), returns " +
                                                                   $"{turns}");
        }

        return turns;
    }
}
