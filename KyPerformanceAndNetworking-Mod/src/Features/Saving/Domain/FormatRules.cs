// FormatRules.cs - Does the game still write its saves in the way this mod was built for? (FND-16)

using System;
using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Saving.Domain;

/// <summary>
///     Does the game still write its saves in the way this mod was built for (FND-16)? Each method that writes or reads
///     a save becomes a short number, made from what it writes in which order.
/// </summary>
internal static class FormatRules
{
    private const ulong Start = 14695981039346656037UL;
    private const ulong Prime = 1099511628211UL;

    /// <summary>Expected outcome: the same number for the same steps in the same order, on every PC.</summary>
    internal static string PrintOf(IEnumerable<string> steps)
    {
        ulong number = Start;
        foreach (char letter in steps.SelectMany(step => step + "|"))
        {
            number = unchecked((number ^ letter) * Prime);
        }

        string print = number.ToString("x16");
        RuleLog.Verbose($"FormatRules.PrintOf: returns {print}");
        return print;
    }

    /// <summary>Expected outcome: the names whose number is another one now, or that are gone.</summary>
    /// <param name="known">Each method with the number it had when this mod was built.</param>
    /// <param name="now">Its number in the running game; null when it is gone.</param>
    internal static IReadOnlyList<string> Changed(IReadOnlyDictionary<string, string> known, Func<string, string> now)
    {
        string[] changed = known.Where(one => now(one.Key) != one.Value).Select(one => one.Key).ToArray();
        RuleLog.Verbose($"FormatRules.Changed: {known.Count} known, returns {changed.Length} changed");
        return changed;
    }
}
