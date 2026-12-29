// WallBox.cs - One closed part of a wall, floor or roof: a box that may be turned (REN-05).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>One closed part of a wall, floor or roof: a box that may be turned (REN-05).</summary>
internal readonly record struct WallBox
{
    internal const float Missed = -1f;
    private const float Along = 1e-6f;

    internal readonly Spot Center;
    private readonly Spot _right;
    private readonly Spot _up;
    private readonly Spot _forward;
    private readonly Spot _half;

    /// <param name="center">Its middle.</param>
    /// <param name="right">Its own direction to the right, one metre long.</param>
    /// <param name="up">Its own direction up, one metre long.</param>
    /// <param name="forward">Its own direction to the front, one metre long.</param>
    /// <param name="half">Half its width, height and depth.</param>
    internal WallBox(Spot center, Spot right, Spot up, Spot forward, Spot half)
    {
        Center = center;
        _right = right;
        _up = up;
        _forward = forward;
        _half = half;
        if (RuleLog.Take("WallBox", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallBox: half {half.X:0.0}/{half.Y:0.0}/{half.Z:0.0}");
        }
    }

    /// <summary>How far it reaches from its middle along the three directions of the world.</summary>
    internal Spot Reach()
    {
        var reach = new Spot(
            Math.Abs(_right.X) * _half.X + Math.Abs(_up.X) * _half.Y + Math.Abs(_forward.X) * _half.Z,
            Math.Abs(_right.Y) * _half.X + Math.Abs(_up.Y) * _half.Y + Math.Abs(_forward.Y) * _half.Z,
            Math.Abs(_right.Z) * _half.X + Math.Abs(_up.Z) * _half.Y + Math.Abs(_forward.Z) * _half.Z);
        if (RuleLog.Take("WallBox.Reach", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallBox.Reach: returns {reach.X:0.0}/{reach.Y:0.0}/{reach.Z:0.0}");
        }

        return reach;
    }

    /// <summary>
    ///     Where a look goes into it. Expected outcome: 0 to 1 for the share of the way; <see cref="Missed" /> when it
    ///     goes past, and when it begins inside.
    /// </summary>
    internal float Entry(in Spot from, in Spot way)
    {
        var to = new Spot(Center.X - from.X, Center.Y - from.Y, Center.Z - from.Z);
        float enters = 0f;
        float leaves = 1f;
        bool hit = Cut(_right.Dot(to), _right.Dot(way), _half.X, ref enters, ref leaves) &&
                   Cut(_up.Dot(to), _up.Dot(way), _half.Y, ref enters, ref leaves) &&
                   Cut(_forward.Dot(to), _forward.Dot(way), _half.Z, ref enters, ref leaves) && enters > 0f;
        if (RuleLog.Take("WallBox.Entry", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallBox.Entry: hit={hit}, at {enters:0.00}");
        }

        return hit ? enters : Missed;
    }

    // the part of the way that lies between two opposite sides
    private static bool Cut(float away, float speed, float half, ref float enters, ref float leaves)
    {
        bool between = Math.Abs(away) <= half;
        if (Math.Abs(speed) > Along)
        {
            float one = (away - half) / speed;
            float other = (away + half) / speed;
            enters = Math.Max(enters, Math.Min(one, other));
            leaves = Math.Min(leaves, Math.Max(one, other));
            between = enters <= leaves;
        }

        if (RuleLog.Take("WallBox.Cut", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallBox.Cut: {enters:0.00} to {leaves:0.00}, returns {between}");
        }

        return between;
    }
}
