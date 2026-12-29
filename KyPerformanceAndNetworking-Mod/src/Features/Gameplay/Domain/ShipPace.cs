// ShipPace.cs - How much stronger sails pull (EXT-04).

using System;

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>How much stronger sails pull (EXT-04). It changes slowly, so a ship never jerks.</summary>
internal sealed class ShipPace
{
    internal const float Most = 1.5f;
    private const float PerSecond = 0.25f;
    private float _now = 1f;

    /// <param name="ready">Is the land ahead there?</param>
    /// <param name="seconds">Since the last question.</param>
    internal float Next(bool ready, float seconds)
    {
        float step = PerSecond * seconds;
        _now = ready ? Math.Min(Most, _now + step) : Math.Max(1f, _now - step);
        return RuleLog.Decision("ShipPace.Next", _now);
    }
}
