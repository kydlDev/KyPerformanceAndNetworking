// StirGrid.cs - Did the support of a piece near this place change since the last look? (SIM-27)

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Buildings.Domain;

/// <summary>
///     Did the support of a piece near this place change since the last look (SIM-27)? Unlike <see cref="ChangeGrid" />
///     it has storeys: a beam in the cellar says nothing to the roof. In a base of 100,000 pieces every change woke all
///     pieces twelve metres around, from the ground to the towers, and half of the base was never done.
/// </summary>
internal sealed class StirGrid
{
    /// <summary>The side of a cube, in metres.</summary>
    internal const float Side = 4f;

    /// <summary>How far, in metres, a piece reaches that touches the changed one: half of the largest.</summary>
    internal const float Neighbour = 5f;

    private readonly Dictionary<(int East, int Up, int North), int> _numbers = new();
    private int _raised;

    /// <param name="east">Where the changed piece is.</param>
    /// <param name="up">Its height.</param>
    /// <param name="north">Where it is.</param>
    /// <param name="own">How far it reaches itself, in metres.</param>
    internal void Added(float east, float up, float north, float own)
    {
        _raised++;
        float reach = own + Neighbour;
        for (int x = Cube(east - reach); x <= Cube(east + reach); x++)
        {
            for (int y = Cube(up - reach); y <= Cube(up + reach); y++)
            {
                for (int z = Cube(north - reach); z <= Cube(north + reach); z++)
                {
                    _numbers[(x, y, z)] = _raised;
                }
            }
        }

        if (RuleLog.Due("StirGrid.Added", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StirGrid.Added", RuleLog.DetailSeconds, $"StirGrid.Added: {_raised} change(s), reach " +
                                                                   $"{reach:0.0}m, {_numbers.Count} cube(s)");
        }
    }

    /// <summary>The number of the cube; it only ever rises.</summary>
    internal int NumberAt(float east, float up, float north)
    {
        int result = _numbers.TryGetValue((Cube(east), Cube(up), Cube(north)), out int number) ? number : 0;
        return RuleLog.Decision("StirGrid.NumberAt", result);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"StirGrid.Clear: {_numbers.Count} cube(s)");
        _numbers.Clear();
    }

    private static int Cube(float metres)
    {
        return RuleLog.Decision("StirGrid.Cube", (int)Math.Floor(metres / Side));
    }
}
