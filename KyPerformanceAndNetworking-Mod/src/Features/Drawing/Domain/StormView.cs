// StormView.cs - The place and the directions of the camera, for the storm in a house (REN-28).

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>The place and the directions of the camera, for the storm in a house (REN-28).</summary>
internal readonly record struct StormView
{
    private readonly (float X, float Y, float Z) _ahead;
    private readonly (float Side, float Height) _edges;
    private readonly (float X, float Y, float Z) _place;
    private readonly (float X, float Y, float Z) _right;
    private readonly (float X, float Y, float Z) _up;

    /// <param name="place">Where the camera is.</param>
    /// <param name="ahead">Where it looks, one metre long.</param>
    /// <param name="right">Its right side, one metre long.</param>
    /// <param name="up">Its upper side, one metre long.</param>
    /// <param name="edges">How far the screen reaches to the side and up, for every metre away.</param>
    /// <param name="inHouse">Is the camera below a roof?</param>
    internal StormView((float X, float Y, float Z) place, (float X, float Y, float Z) ahead,
        (float X, float Y, float Z) right, (float X, float Y, float Z) up, (float Side, float Height) edges,
        bool inHouse)
    {
        _place = place;
        _ahead = ahead;
        _right = right;
        _up = up;
        _edges = edges;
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

    /// <summary>The place so far ahead that is seen there on the screen.</summary>
    /// <param name="away">Metres from the camera.</param>
    /// <param name="side">-1 is the left edge of the screen, 1 the right one.</param>
    /// <param name="height">-1 is the lower edge of the screen, 1 the upper one.</param>
    internal (float X, float Y, float Z) At(float away, float side, float height)
    {
        float right = side * _edges.Side * away;
        float up = height * _edges.Height * away;
        return RuleLog.Decision("StormView.At", (_place.X + _ahead.X * away + _right.X * right + _up.X * up,
            _place.Y + _ahead.Y * away + _right.Y * right + _up.Y * up,
            _place.Z + _ahead.Z * away + _right.Z * right + _up.Z * up));
    }
}
