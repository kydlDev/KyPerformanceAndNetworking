// StormView.cs - The place and the directions of the camera, for the storm in a house (REN-28).

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>The place and the directions of the camera, for the storm in a house (REN-28).</summary>
internal readonly struct StormView
{
    private readonly (float X, float Y, float Z) _place;
    private readonly (float X, float Y, float Z) _ahead;
    private readonly (float X, float Y, float Z) _right;

    /// <param name="place">Where the camera is.</param>
    /// <param name="ahead">Where it looks, one metre long.</param>
    /// <param name="right">Its right side, one metre long.</param>
    /// <param name="inHouse">Is the camera below a roof?</param>
    internal StormView((float X, float Y, float Z) place, (float X, float Y, float Z) ahead,
        (float X, float Y, float Z) right, bool inHouse)
    {
        _place = place;
        _ahead = ahead;
        _right = right;
        InHouse = inHouse;
        if (RuleLog.Due("StormView", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StormView", RuleLog.DetailSeconds, $"StormView: at {place}, in a house={inHouse}");
        }
    }

    internal bool InHouse { get; }

    /// <summary>How far ahead of the camera a place is, in metres; less than 0 is behind it.</summary>
    internal float Away((float X, float Y, float Z) place)
    {
        float result = (place.X - _place.X) * _ahead.X + (place.Y - _place.Y) * _ahead.Y +
                       (place.Z - _place.Z) * _ahead.Z;
        return RuleLog.Decision("StormView.Away", result);
    }

    /// <summary>The place so far ahead and so far to the right.</summary>
    internal (float X, float Y, float Z) At(float away, float right)
    {
        return RuleLog.Decision("StormView.At", (_place.X + _ahead.X * away + _right.X * right,
            _place.Y + _ahead.Y * away + _right.Y * right, _place.Z + _ahead.Z * away + _right.Z * right));
    }
}
