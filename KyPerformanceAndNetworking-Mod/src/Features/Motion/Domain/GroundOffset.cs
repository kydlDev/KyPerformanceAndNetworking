// GroundOffset.cs - How high a figure stands above the ground between two messages (MOT-05).

using System;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     How high a figure stands above the ground between two messages (MOT-05). Only who stood on bare ground at the
///     last two known places follows it; on floors, in the air and in water the known places alone count.
/// </summary>
internal sealed class GroundOffset
{
    private const float OnGround = 0.3f;
    private const float Nothing = float.NaN;
    private float _before = Nothing;
    private float _last = Nothing;

    internal bool Follows => RuleLog.Decision("GroundOffset.Follows", IsOn(_before) && IsOn(_last));

    /// <summary>A message came: how high above the ground was the figure?</summary>
    internal void Known(float height, float ground)
    {
        _before = _last;
        _last = height - ground;
        RuleLog.Decision("GroundOffset.Known", _last);
    }

    internal float Height(float ground)
    {
        return RuleLog.Decision("GroundOffset.Height", ground + _last);
    }

    private static bool IsOn(float offset)
    {
        return RuleLog.Decision("GroundOffset.IsOn", !float.IsNaN(offset) && Math.Abs(offset) <= OnGround);
    }
}
