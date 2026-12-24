// PileRules.cs - May two stacks on the ground become one? (SIM-19)

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Gameplay.Domain;

/// <summary>May two stacks on the ground become one (SIM-19)?</summary>
internal static class PileRules
{
    /// <summary>In metres, as in the game's own rule for more than 200 items.</summary>
    internal const float Reach = 4f;

    /// <summary>Is there room for all of it? A stack is never cut.</summary>
    internal static bool Fits(int here, int there, int most) => most > 1 && here + there <= most;

    /// <summary>What other mods wrote on the items must be the same.</summary>
    internal static bool SameNotes(IReadOnlyDictionary<string, string> left, IReadOnlyDictionary<string, string> right)
    {
        bool same = left.Count == right.Count &&
                    left.All(note => right.TryGetValue(note.Key, out string other) && other == note.Value);
        RuleLog.Verbose($"PileRules.SameNotes: {left.Count} and {right.Count} note(s), returns {same}");
        return same;
    }
}
