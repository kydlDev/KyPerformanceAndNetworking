// DoubleEdits.cs - Two records with changes of the same ground become one (STR-12).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Two records with changes of the same ground become one (STR-12). The one with the most changes stays, as in the
///     game, but it takes over every point that only the other one had changed.
/// </summary>
internal static class DoubleEdits
{
    /// <summary>Which record stays? The first one with the most changes.</summary>
    internal static int Keeper(IReadOnlyList<int> operations)
    {
        int keeper = 0;
        for (int i = 1; i < operations.Count; i++)
        {
            keeper = operations[i] > operations[keeper] ? i : keeper;
        }

        RuleLog.Verbose($"DoubleEdits.Keeper: {operations.Count} record(s), returns {keeper}");
        return keeper;
    }

    /// <summary>Takes over every point that only the other record has changed.</summary>
    /// <param name="mine">The points the staying record has changed; it is marked here.</param>
    /// <param name="others">The points the other record has changed.</param>
    /// <param name="take">Copies the values of one point.</param>
    internal static int TakeOver(bool[] mine, bool[] others, Action<int> take)
    {
        int taken = 0;
        for (int i = 0; i < Math.Min(mine.Length, others.Length); i++)
        {
            if (others[i] && !mine[i])
            {
                take(i);
                mine[i] = true;
                taken++;
            }
        }

        RuleLog.Verbose($"DoubleEdits.TakeOver: returns {taken} of {others.Length} point(s)");
        return taken;
    }
}
