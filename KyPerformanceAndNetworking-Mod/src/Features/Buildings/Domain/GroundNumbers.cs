// GroundNumbers.cs - Has the ground at a place changed its shape since the last look? (SIM-01)

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Has the ground at a place changed its shape since the last look (SIM-01)? Every square of land has a number that
///     rises with each change of the ground on it or right beside it. Digging in one place leaves all others alone.
/// </summary>
internal sealed class GroundNumbers
{
    /// <summary>The side of a square, in metres.</summary>
    internal const float Side = 16f;

    /// <summary>How far beyond its edge a tile matters, in metres: more than half of the largest piece.</summary>
    internal const float Margin = 20f;

    // then it starts again; every old answer is void once
    private const int MostSquares = 100000;
    private readonly Dictionary<(int East, int North), int> _numbers = new();
    private int _others;
    private int _raised;

    /// <summary>A tile of ground changed. Expected outcome: new numbers on it and around it.</summary>
    /// <param name="east">Its middle.</param>
    /// <param name="north">Its middle.</param>
    /// <param name="half">Half of its side, in metres.</param>
    internal void Raise(float east, float north, float half)
    {
        if (_numbers.Count >= MostSquares)
        {
            Clear();
        }

        _raised++;
        float reach = half + Margin;
        for (int x = Square(east - reach); x <= Square(east + reach); x++)
        {
            for (int z = Square(north - reach); z <= Square(north + reach); z++)
            {
                _numbers[(x, z)] = _raised;
            }
        }

        RuleLog.Verbose($"GroundNumbers.Raise: {east:0}/{north:0}, number {_raised}, {_numbers.Count} square(s)");
    }

    internal int At(float east, float north)
    {
        int result = _numbers.TryGetValue((Square(east), Square(north)), out int number) ? number : _others;
        return RuleLog.Decision("GroundNumbers.At", result);
    }

    /// <summary>Expected outcome: no number from before is ever given out again.</summary>
    internal void Clear()
    {
        _raised++;
        _others = _raised;
        _numbers.Clear();
        RuleLog.Verbose($"GroundNumbers.Clear: all others have {_others}");
    }

    private static int Square(float metres)
    {
        return RuleLog.Decision("GroundNumbers.Square", (int)Math.Floor(metres / Side));
    }
}
