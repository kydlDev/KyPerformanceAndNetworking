// OreStacks.cs - Many equal pieces of ore as few full stacks (EXT-02).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Mining.Domain;

/// <summary>Many equal pieces of ore as few full stacks (EXT-02).</summary>
internal static class OreStacks
{
    /// <summary>Expected outcome: as few stacks as possible with the same amount together.</summary>
    /// <param name="amount">All pieces.</param>
    /// <param name="most">What fits into one stack.</param>
    internal static IReadOnlyList<int> Of(int amount, int most)
    {
        var stacks = new List<int>();
        for (int left = amount; left > 0; left -= Math.Max(1, most))
        {
            stacks.Add(Math.Min(left, Math.Max(1, most)));
        }

        RuleLog.Verbose($"OreStacks.Of: {amount} of at most {most}, returns {stacks.Count} stack(s)");
        return stacks;
    }
}
