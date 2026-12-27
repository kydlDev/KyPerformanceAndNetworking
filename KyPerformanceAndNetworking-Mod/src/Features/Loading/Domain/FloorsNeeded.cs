// FloorsNeeded.cs - Which floors must stand before the animals near the player are created? (STR-29)

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Which floors must stand before the animals near the player are created (STR-29)? Only those that can reach under
///     their feet. While all walls of the nine cells around every animal came first, 78,000 objects of a base stood
///     before the loading screen went away (2026-12-27).
/// </summary>
internal sealed class FloorsNeeded
{
    /// <summary>No floor piece reaches farther than that from its middle, in metres.</summary>
    internal const float Reach = 6f;

    private const float CellMetres = 3f;
    private readonly HashSet<(int East, int North)> _cells = new();

    /// <summary>An animal waits here.</summary>
    internal void Add(float east, float north)
    {
        (int East, int North) low = CellOf(east - Reach, north - Reach);
        (int East, int North) high = CellOf(east + Reach, north + Reach);
        for (int x = low.East; x <= high.East; x++)
        {
            for (int y = low.North; y <= high.North; y++)
            {
                _cells.Add((x, y));
            }
        }

        RuleLog.Verbose($"FloorsNeeded.Add: {east:0.0}, {north:0.0}, {_cells.Count} cell(s)");
    }

    /// <summary>Can a floor whose middle is here reach under one of them?</summary>
    internal bool Needs(float east, float north)
    {
        return RuleLog.Decision("FloorsNeeded.Needs", _cells.Contains(CellOf(east, north)));
    }

    internal void Clear()
    {
        RuleLog.Verbose($"FloorsNeeded.Clear: {_cells.Count} cell(s)");
        _cells.Clear();
    }

    private static (int East, int North) CellOf(float east, float north)
    {
        return RuleLog.Decision("FloorsNeeded.CellOf",
            ((int)Math.Floor(east / CellMetres), (int)Math.Floor(north / CellMetres)));
    }
}
