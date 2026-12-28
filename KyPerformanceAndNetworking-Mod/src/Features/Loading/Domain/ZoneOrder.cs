// ZoneOrder.cs - The zones around a player, the nearest first (STR-07).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>The zones around a player, the nearest first (STR-07).</summary>
internal static class ZoneOrder
{
    private static readonly Dictionary<int, IReadOnlyList<KeyValuePair<int, int>>> Known = new();

    /// <summary>
    ///     Steps from the player's own zone to every zone of the square around it. Expected outcome: the own zone
    ///     first, then outwards; each zone once.
    /// </summary>
    /// <param name="radius">Zones in each direction.</param>
    internal static IReadOnlyList<KeyValuePair<int, int>> Around(int radius)
    {
        if (!Known.TryGetValue(radius, out IReadOnlyList<KeyValuePair<int, int>> steps))
        {
            steps = (from y in Enumerable.Range(-radius, Units.Twice * radius + 1)
                     from x in Enumerable.Range(-radius, Units.Twice * radius + 1)
                     orderby x * x + y * y
                     select new KeyValuePair<int, int>(x, y)).ToArray();
            Known[radius] = steps;
        }

        if (RuleLog.Due("ZoneOrder.Around", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ZoneOrder.Around", RuleLog.DetailSeconds,
                $"ZoneOrder.Around: radius={radius}, returns {steps.Count} zone(s)");
        }

        return steps;
    }
}
