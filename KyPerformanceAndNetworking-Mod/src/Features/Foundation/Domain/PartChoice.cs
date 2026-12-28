// PartChoice.cs - Which parts of the mod does this start of the game leave out or add? (FND-19)

using System;
using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Which parts of the mod does this start of the game leave out or add (FND-19)? Written behind the command line of
///     the game, for comparisons: "-kypan-off all -kypan-on smoke" is the mod with only one of its new parts.
/// </summary>
internal static class PartChoice
{
    internal const string OffMark = "-kypan-off";
    internal const string OnMark = "-kypan-on";

    /// <summary>Expected outcome: what is switched, in this order: first what goes off, then what goes on.</summary>
    /// <param name="line">The words of the command line.</param>
    internal static IReadOnlyList<(string Part, bool On)> Of(IReadOnlyList<string> line)
    {
        var result = Behind(line, OffMark).Select(part => (part, false))
            .Concat(Behind(line, OnMark).Select(part => (part, true))).ToList();
        RuleLog.Verbose($"PartChoice.Of: {result.Count} part(s) named");
        return result;
    }

    private static IEnumerable<string> Behind(IReadOnlyList<string> line, string mark)
    {
        string names = "";
        for (int i = 0; i + 1 < line.Count; i++)
        {
            names = line[i].Equals(mark, StringComparison.OrdinalIgnoreCase) ? line[i + 1] : names;
        }

        RuleLog.Verbose($"PartChoice.Behind: {mark} \"{names}\"");
        return names.Split(',').Select(name => name.Trim().ToLowerInvariant()).Where(name => name.Length > 0);
    }
}
