// ChangeGrid.cs - Has anything been added near a place since the last look? (FND-01, SIM-01, SIM-03)

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Has anything been added near a place since the last look (FND-01, SIM-01, SIM-03)? The land is cut into squares
///     with a number each. Something new raises the numbers of all squares it can touch, so a look at one square is
///     enough.
/// </summary>
internal sealed class ChangeGrid
{
    /// <summary>The side of a square, in metres.</summary>
    internal const float Side = 8f;

    /// <summary>How far, in metres, something new can matter: half of the largest piece and a bit.</summary>
    internal const float Reach = 12f;

    private readonly Dictionary<(int East, int North), int> _numbers = new();
    private int _raised;

    internal void Added(float east, float north)
    {
        _raised++;
        for (int x = Square(east - Reach); x <= Square(east + Reach); x++)
        {
            for (int z = Square(north - Reach); z <= Square(north + Reach); z++)
            {
                _numbers[(x, z)] = _raised;
            }
        }

        if (RuleLog.Due("ChangeGrid.Added", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChangeGrid.Added", RuleLog.DetailSeconds, $"ChangeGrid.Added: {_raised} added, " +
                                                                     $"{_numbers.Count} square(s)");
        }
    }

    /// <summary>The number of the square; it only ever rises.</summary>
    internal int NumberAt(float east, float north)
    {
        int result = _numbers.TryGetValue((Square(east), Square(north)), out int number) ? number : 0;
        return RuleLog.Decision("ChangeGrid.NumberAt", result);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"ChangeGrid.Clear: {_numbers.Count} square(s)");
        _numbers.Clear();
    }

    private static int Square(float metres)
    {
        return RuleLog.Decision("ChangeGrid.Square", (int)Math.Floor(metres / Side));
    }
}
