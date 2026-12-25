// ReflectionNeed.cs - Is a new picture for the reflections needed? (REN-12)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Is a new picture for the reflections needed (REN-12)? The game draws the whole land around you into six pictures
///     every three seconds, also while you stand in your base and nothing changes.
/// </summary>
internal sealed class ReflectionNeed
{
    /// <summary>So many metres change what is seen in water and metal.</summary>
    internal const float Moved = 1.5f;

    /// <summary>The sun goes on, and somebody may have lit a torch.</summary>
    internal const float LongestSeconds = 9f;

    private double _at = double.NegativeInfinity;
    private string _weather = "";
    private float _x, _y, _z;

    /// <summary>Expected outcome: true when there is no picture yet, or when it is no longer right.</summary>
    internal bool IsDue(double now, (float X, float Y, float Z) place, string weather)
    {
        float x = place.X - _x, y = place.Y - _y, z = place.Z - _z;
        bool due = now - _at >= LongestSeconds || now < _at || weather != _weather ||
                   x * x + y * y + z * z > Moved * Moved;
        return RuleLog.Decision("ReflectionNeed.IsDue", due);
    }

    internal void Taken(double now, (float X, float Y, float Z) place, string weather)
    {
        (_x, _y, _z) = place;
        _at = now;
        _weather = weather;
        RuleLog.Verbose($"ReflectionNeed.Taken: at {now:0.0}s, weather {weather}");
    }

    internal void Clear()
    {
        RuleLog.Verbose($"ReflectionNeed.Clear: last picture at {_at:0.0}s");
        _at = double.NegativeInfinity;
    }
}
