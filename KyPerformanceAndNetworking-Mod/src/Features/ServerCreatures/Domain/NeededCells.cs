// NeededCells.cs - The ground around creatures, in squares (OWN-13).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

/// <summary>
///     The ground around creatures, in squares of 16 m (OWN-13). Several creatures in one square count once.
/// </summary>
internal sealed class NeededCells
{
    internal const float Side = 16f;
    private readonly HashSet<(int X, int Z)> _cells = new();
    private readonly int _rings;

    /// <param name="rings">How many squares around the one of a creature are needed, too.</param>
    internal NeededCells(int rings)
    {
        _rings = rings;
        RuleLog.Verbose($"NeededCells: {rings} ring(s)");
    }

    internal int Count => _cells.Count;

    internal void Add(float x, float z)
    {
        (int column, int row) = At(x, z);
        for (int i = -_rings; i <= _rings; i++)
        {
            for (int j = -_rings; j <= _rings; j++)
            {
                _cells.Add((column + i, row + j));
            }
        }

        RuleLog.Verbose($"NeededCells.Add: {_cells.Count} cell(s)");
    }

    internal bool Has(float x, float z)
    {
        return RuleLog.Decision("NeededCells.Has", _cells.Contains(At(x, z)));
    }

    internal void Clear()
    {
        RuleLog.Verbose($"NeededCells.Clear: {_cells.Count} cell(s)");
        _cells.Clear();
    }

    private static (int X, int Z) At(float x, float z)
    {
        return RuleLog.Decision("NeededCells.At", ((int)Math.Floor(x / Side), (int)Math.Floor(z / Side)));
    }
}
