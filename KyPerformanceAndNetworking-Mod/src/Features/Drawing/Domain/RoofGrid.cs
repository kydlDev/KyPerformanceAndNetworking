// RoofGrid.cs - How high is the highest roof over each square metre around the player? (REN-28)

using System;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     How high is the highest roof over each square metre around the player (REN-28)? A table of a fixed size that
///     moves with him, so an answer is one look into it. It is asked some thousand times for every picture of a storm.
/// </summary>
internal sealed class RoofGrid
{
    /// <summary>So far around the player the roofs are known, in metres. No room in view is longer.</summary>
    internal const int Reach = 48;

    /// <summary>All squares of one round.</summary>
    internal const int Squares = Across * Across;

    private const int Across = Reach * 2 + 1;

    // a power of two larger than the squares of a round, so two of them never share a place
    private const int Side = 128;
    private const int Last = Side - 1;

    // what lies on a floor does not count as below it
    private const float Slack = 0.2f;

    private readonly float[] _heights = new float[Side * Side];
    private readonly int[] _x = new int[Side * Side];
    private readonly int[] _z = new int[Side * Side];

    internal RoofGrid()
    {
        Clear();
        RuleLog.Verbose($"RoofGrid: {Squares} square(s)");
    }

    /// <summary>Nothing is known: nowhere is a roof.</summary>
    internal void Clear()
    {
        for (int i = 0; i < _heights.Length; i++)
        {
            _heights[i] = float.NegativeInfinity;
            _x[i] = int.MinValue;
            _z[i] = int.MinValue;
        }

        RuleLog.Verbose($"RoofGrid.Clear: {_heights.Length} place(s)");
    }

    /// <summary>The square with this number in the round around the player.</summary>
    /// <param name="number">0 up to <see cref="Squares" />, then the round begins again.</param>
    /// <param name="x">Where the player is.</param>
    /// <param name="z">Where the player is, to the north.</param>
    internal static (int X, int Z) Square(int number, float x, float z)
    {
        int turn = number % Squares;
        return RuleLog.Decision("RoofGrid.Square", ((int)Math.Floor(x) + turn % Across - Reach,
            (int)Math.Floor(z) + turn / Across - Reach));
    }

    internal void Put((int X, int Z) square, float height)
    {
        int place = PlaceOf(square.X, square.Z);
        _heights[place] = height;
        _x[place] = square.X;
        _z[place] = square.Z;
        if (RuleLog.Due("RoofGrid.Put", RuleLog.DetailSeconds))
        {
            RuleLog.Every("RoofGrid.Put", RuleLog.DetailSeconds, $"RoofGrid.Put: {square}, {height:0.0}m");
        }
    }

    /// <summary>Is this place below a roof? Expected outcome: false where nothing is known.</summary>
    internal bool IsBelow(float x, float y, float z)
    {
        int left = (int)Math.Floor(x);
        int north = (int)Math.Floor(z);
        int place = PlaceOf(left, north);
        return RuleLog.Decision("RoofGrid.IsBelow",
            _x[place] == left && _z[place] == north && y < _heights[place] - Slack);
    }

    private static int PlaceOf(int x, int z)
    {
        return RuleLog.Decision("RoofGrid.PlaceOf", (x & Last) + (z & Last) * Side);
    }
}
