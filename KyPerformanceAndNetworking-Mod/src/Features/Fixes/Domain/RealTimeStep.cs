// RealTimeStep.cs - The real time since the last call, for something the game advances by a fixed step (FIX-13).

namespace KyPerformanceAndNetworking.Features.Fixes.Domain;

/// <summary>
///     The real time since the last call, for something the game advances by a fixed step per frame (FIX-13). The night
///     is skipped that way: with 10 frames a second it takes 60 seconds instead of 12.
/// </summary>
internal sealed class RealTimeStep
{
    /// <summary>A longer gap is a pause and not a slow frame.</summary>
    internal const double LongestSeconds = 1d;

    private double _last = double.NaN;

    /// <summary>Expected outcome: the real seconds since the last call; the game's own step after a pause.</summary>
    internal float Take(double now, float gameStep)
    {
        double passed = now - _last;
        float step = passed >= 0d && passed <= LongestSeconds ? (float)passed : gameStep;
        _last = now;
        if (RuleLog.Due("RealTimeStep.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RealTimeStep.Take", RuleLog.DetailSeconds,
                $"RealTimeStep.Take: game={gameStep:0.000}s, real={passed:0.000}s -> {step:0.000}s");
        }

        return step;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"RealTimeStep.Clear: last call at {_last:0.0}s");
        _last = double.NaN;
    }
}
