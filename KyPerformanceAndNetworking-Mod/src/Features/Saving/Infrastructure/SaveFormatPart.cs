// SaveFormatPart.cs - The first part of every feature that touches saves: without the known format it stays off
// (FND-16).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     The first part of every feature that touches saves: without the known format it stays off (FND-16). The parts
///     behind it are not even tried then.
/// </summary>
internal sealed class SaveFormatPart : IPatchPart
{
    public string Name => "the save format";

    public IReadOnlyList<string> Methods { get; } = Array.Empty<string>();

    public bool Attach()
    {
        bool fits = SaveFormat.Fits();
        ModLog.Verbose($"SaveFormatPart.Attach: returns {fits}");
        return fits;
    }

    public bool Detach()
    {
        // it patches nothing, so nothing can be left
        return RuleLog.Decision("SaveFormatPart.Detach", Methods.Count == 0);
    }

    public string FindRival()
    {
        return RuleLog.Decision("SaveFormatPart.FindRival", (string)null);
    }
}
