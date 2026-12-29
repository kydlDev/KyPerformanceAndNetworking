// TreeRule.cs - Where a kind of tree may stand (REN-18).

using System;

namespace KyPerformanceAndNetworking.Features.FarView.Domain;

/// <summary>A place for a tree: height above the water, how level it is (1 = flat), metres to the middle.</summary>
internal readonly record struct TreeGround
{
    internal TreeGround(float altitude, float level, float fromMiddle)
    {
        Altitude = altitude;
        Level = level;
        FromMiddle = fromMiddle;
        RuleLog.Verbose($"TreeGround: {altitude:0.0}m, level {level:0.00}, {fromMiddle:0}m from the middle");
    }

    internal float Altitude { get; }

    internal float Level { get; }

    internal float FromMiddle { get; }
}

/// <summary>
///     Where a kind of tree may stand (REN-18), with the limits of the game. A distance of 0 is no limit.
/// </summary>
internal sealed class TreeRule
{
    private const double DegreesToRadians = Math.PI / 180d;
    private readonly float _farthest;
    private readonly float _flattest;
    private readonly float _highest;
    private readonly float _lowest;
    private readonly float _nearest;
    private readonly float _steepest;

    internal TreeRule(float lowest, float highest, float leastTilt, float mostTilt, float nearest, float farthest)
    {
        (_lowest, _highest, _nearest, _farthest) = (lowest, highest, nearest, farthest);
        _steepest = (float)Math.Cos(DegreesToRadians * mostTilt);
        _flattest = (float)Math.Cos(DegreesToRadians * leastTilt);
        RuleLog.Verbose($"TreeRule: {lowest:0} to {highest:0}m, {leastTilt:0} to {mostTilt:0} degrees");
    }

    internal bool Allows(TreeGround ground)
    {
        bool high = ground.Altitude >= _lowest && ground.Altitude <= _highest;
        bool level = ground.Level >= _steepest && ground.Level <= _flattest;
        return RuleLog.Decision("TreeRule.Allows", high && level && IsInRing(ground.FromMiddle));
    }

    private bool IsInRing(float metres)
    {
        return RuleLog.Decision("TreeRule.IsInRing",
            (_nearest <= 0f || metres >= _nearest) && (_farthest <= 0f || metres <= _farthest));
    }
}
