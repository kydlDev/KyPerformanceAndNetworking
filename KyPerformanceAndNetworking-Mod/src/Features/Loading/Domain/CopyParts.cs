// CopyParts.cs - Which parts of a model does a copy of it need? (STR-24, STR-26)

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Which parts of a model does a copy of it need (STR-24, STR-26)? A model is a tree: every part knows the number
///     of the part above it, and that one always comes first in the list.
/// </summary>
internal static class CopyParts
{
    /// <summary>The part above the first one.</summary>
    internal const int Top = -1;

    /// <summary>
    ///     Everything but the unused parts and what hangs below them. Expected outcome: an unused part stays when
    ///     somebody outside of it points into it, and so does everything above and below it.
    /// </summary>
    /// <param name="above">For each part the number of the one above it.</param>
    /// <param name="unused">Parts the game switches off in every copy.</param>
    /// <param name="links">Who points at whom.</param>
    internal static bool[] WithoutUnused(IReadOnlyList<int> above, ICollection<int> unused,
        IReadOnlyCollection<(int From, int To)> links)
    {
        int[] group = new int[above.Count];
        for (int i = 0; i < above.Count; i++)
        {
            int up = above[i] == Top ? Top : group[above[i]];
            group[i] = up == Top && unused.Contains(i) ? i : up;
        }

        // a part that stays can point into the next one
        var needed = new HashSet<int> { Top };
        bool more = true;
        while (more)
        {
            more = links.Count(link => needed.Contains(group[link.From]) && needed.Add(group[link.To])) > 0;
        }

        bool[] keep = group.Select(needed.Contains).ToArray();
        RuleLog.Verbose($"CopyParts.WithoutUnused: {keep.Count(one => one)} of {keep.Length} stay");
        return keep;
    }

    /// <summary>Only the wanted parts and everything above them.</summary>
    internal static bool[] OnlyWanted(IReadOnlyList<int> above, ICollection<int> wanted)
    {
        bool[] keep = new bool[above.Count];
        for (int i = above.Count - 1; i >= 0; i--)
        {
            keep[i] = keep[i] || i == 0 || wanted.Contains(i);
            if (keep[i] && above[i] != Top)
            {
                keep[above[i]] = true;
            }
        }

        RuleLog.Verbose($"CopyParts.OnlyWanted: {keep.Count(one => one)} of {keep.Length} stay");
        return keep;
    }
}
