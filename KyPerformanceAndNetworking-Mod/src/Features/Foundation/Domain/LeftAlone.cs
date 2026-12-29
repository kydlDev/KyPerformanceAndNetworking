// LeftAlone.cs - Kinds of objects that another mod wants us to leave to the game (FND-05).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>Kinds of objects that another mod wants us to leave to the game (FND-05).</summary>
internal static class LeftAlone
{
    private static readonly HashSet<int> Kinds = new();

    internal static int Count => Kinds.Count;

    /// <param name="kind">The game's number of a prefab.</param>
    internal static void Add(int kind)
    {
        Kinds.Add(kind);
        RuleLog.Verbose($"LeftAlone.Add: {kind}, {Kinds.Count} kind(s)");
    }

    internal static bool Has(int kind)
    {
        return RuleLog.Decision("LeftAlone.Has", Kinds.Count > 0 && Kinds.Contains(kind));
    }

    internal static void Clear()
    {
        RuleLog.Verbose($"LeftAlone.Clear: {Kinds.Count} kind(s)");
        Kinds.Clear();
    }
}
