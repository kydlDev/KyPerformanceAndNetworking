// PathMapRules.cs - Must the path map of a piece of land be built again? (SIM-11)

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Creatures.Domain;

/// <summary>
///     Must the path map of a piece of land be built again (SIM-11)? The game does it every five seconds for every
///     piece and size of creature that somebody uses. Here only when something was added, removed or changed on it, and
///     for a while after that, because trees fall and doors swing. Once a minute in any case.
/// </summary>
internal sealed class PathMapRules
{
    /// <summary>The side of a piece of land, as in the game.</summary>
    internal const float Side = 32f;

    /// <summary>So long after a change it is built again and again as in the game.</summary>
    internal const double After = 20d;

    /// <summary>In any case after so long.</summary>
    internal const double Longest = 60d;

    // half of a large piece or tree
    private const float Reach = 8f;

    private readonly Dictionary<(int East, int North), double> _changed = new();

    /// <summary>Something changed at this place.</summary>
    /// <param name="east">Metres.</param>
    /// <param name="north">Metres.</param>
    /// <param name="half">Half the size of what changed; 0 for a single thing.</param>
    /// <param name="now">Seconds.</param>
    internal void Changed(float east, float north, float half, double now)
    {
        float reach = half + Reach;
        for (int x = Tile(east - reach); x <= Tile(east + reach); x++)
        {
            for (int z = Tile(north - reach); z <= Tile(north + reach); z++)
            {
                _changed[(x, z)] = now;
            }
        }

        if (RuleLog.Due("PathMapRules.Changed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMapRules.Changed", RuleLog.DetailSeconds, $"PathMapRules.Changed: {_changed.Count} " +
                                                                         $"piece(s) of land changed");
        }
    }

    /// <param name="x">The game's number of the piece of land.</param>
    /// <param name="z">The game's number of the piece of land.</param>
    /// <param name="builtAt">When it was built the last time; negative for never.</param>
    /// <param name="now">Seconds.</param>
    internal bool MustBuild(int x, int z, double builtAt, double now)
    {
        bool changed = _changed.TryGetValue((x, z), out double at) && at + After > builtAt;
        bool must = builtAt < 0d || changed || now - builtAt > Longest;
        if (RuleLog.Due("PathMapRules.MustBuild", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMapRules.MustBuild", RuleLog.DetailSeconds, $"PathMapRules.MustBuild: {x}/{z}, built " +
                                                                           $"{now - builtAt:0}s ago, " +
                                                                           $"changed={changed}, returns {must}");
        }

        return must;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"PathMapRules.Clear: {_changed.Count} piece(s) of land");
        _changed.Clear();
    }

    private static int Tile(float metres)
    {
        return RuleLog.Decision("PathMapRules.Tile", (int)Math.Floor((metres + Side * Units.Half) / Side));
    }
}
