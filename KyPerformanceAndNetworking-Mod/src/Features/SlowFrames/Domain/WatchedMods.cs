// WatchedMods.cs - Which mods, and which of their methods, are measured for slow frames? (OWN-10)

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.SlowFrames.Domain;

/// <summary>Which mods, and which of their methods, are measured for slow frames (OWN-10)?</summary>
internal static class WatchedMods
{
    private const string Core = "com.kydldev.KydlCore";

    /// <summary>What the engine calls by itself in every frame or physics step.</summary>
    internal static IReadOnlyList<string> Steps { get; } = new[] { "Update", "LateUpdate", "FixedUpdate" };

    /// <summary>Every mod but this one and what it is built on: their work has its own report.</summary>
    internal static bool Watches(string mod, string own)
    {
        bool result = !string.IsNullOrEmpty(mod) && !mod.Equals(own, StringComparison.OrdinalIgnoreCase) &&
                      !mod.Equals(Core, StringComparison.OrdinalIgnoreCase);
        return RuleLog.Decision("WatchedMods.Watches", result);
    }
}
