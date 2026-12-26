// WallRules.cs - Can nobody look through this piece? (REN-05)

using System;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>
///     Can nobody look through this piece (REN-05)? Only names that are surely a closed wall, floor or roof count.
///     Anything else, also of other mods, lets the look through: then a thing is drawn that could have been left out.
/// </summary>
internal static class WallRules
{
    private static readonly string[] Closed =
    {
        "wall", "floor", "roof", "pillar", "marble", "stone_arch", "stone_stair"
    };

    private static readonly string[] Open =
    {
        "iron_", "grate", "crystal", "glass", "window", "fence", "stake", "gate", "door", "arch_", "ladder", "rail",
        "divider", "decowall", "deco_wall", "torch", "table", "bench", "throne", "ribs", "item", "sign", "banner",
        "column", "metal_wall"
    };

    /// <param name="name">The name of the piece in the game's list.</param>
    internal static bool Blocks(string name)
    {
        bool result = Closed.Any(part => Has(name, part)) && !Open.Any(part => Has(name, part));
        return RuleLog.Decision("WallRules.Blocks", result);
    }

    private static bool Has(string name, string part)
    {
        return RuleLog.Decision("WallRules.Has", name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
