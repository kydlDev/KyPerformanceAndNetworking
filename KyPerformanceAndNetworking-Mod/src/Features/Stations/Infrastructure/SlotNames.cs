// SlotNames.cs - The names of the places of a cooking station, made once (SIM-17).

using System.Collections.Generic;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Stations.Infrastructure;

/// <summary>The names of the places of a cooking station, made once (SIM-17).</summary>
internal static class SlotNames
{
    private static readonly List<int> Names = new();

    /// <summary>The number of the name of a place, as the game's records know it.</summary>
    internal static int Of(int slot)
    {
        while (Names.Count <= slot)
        {
            Names.Add($"slot{Names.Count}".GetStableHashCode());
        }

        if (RuleLog.Due("SlotNames.Of", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlotNames.Of", RuleLog.DetailSeconds, $"SlotNames.Of: slot {slot} of {Names.Count}");
        }

        return Names[slot];
    }
}
