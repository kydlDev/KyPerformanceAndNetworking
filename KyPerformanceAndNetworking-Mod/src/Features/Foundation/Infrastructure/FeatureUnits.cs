// FeatureUnits.cs - Makes a feature from its patches, with the shared list of owned game methods and the mod's log.

using System;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Execution;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>Makes a feature from its patches, with the shared list of owned game methods and the mod's log.</summary>
internal static class FeatureUnits
{
    /// <param name="id">The plan's ID, for example NET-01.</param>
    /// <param name="clearWorld">Forgets everything about the world that was left.</param>
    /// <param name="parts">The feature's patches.</param>
    internal static FeatureUnit Make(string id, Action clearWorld, params IPatchPart[] parts)
    {
        var unit = new FeatureUnit(id, new PatchGroup(parts), FeatureBook.Hooks, clearWorld, line => ModLog.Warn(line));
        foreach (ListenerPart part in parts.OfType<ListenerPart>())
        {
            part.Owner = unit;
        }

        ModLog.Verbose($"FeatureUnits.Make: {id} with {parts.Length} patch(es)");
        return unit;
    }
}
