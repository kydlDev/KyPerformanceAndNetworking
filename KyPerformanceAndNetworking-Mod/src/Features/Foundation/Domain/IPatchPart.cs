// IPatchPart.cs - One patch class of a feature, as the pure code sees it (FND-04).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>One patch class of a feature, as the pure code sees it (FND-04).</summary>
internal interface IPatchPart
{
    /// <summary>The name for the log.</summary>
    string Name { get; }

    /// <summary>The game methods it patches, as Class.Method.</summary>
    IReadOnlyList<string> Methods { get; }

    /// <summary>Attaches the patch. Expected outcome: true; false when the game no longer fits. Never throws.</summary>
    bool Attach();

    /// <summary>
    ///     Removes whatever is attached, also after an Attach that only got half way. Expected outcome: true. Never
    ///     throws.
    /// </summary>
    bool Detach();

    /// <summary>Another mod that replaces or rewrites one of the methods, or null. Never throws.</summary>
    string FindRival();
}
