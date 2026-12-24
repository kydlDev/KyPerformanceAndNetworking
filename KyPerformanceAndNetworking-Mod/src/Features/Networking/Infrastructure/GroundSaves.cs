// GroundSaves.cs - Several changes of the ground in one frame are stored once (NET-07).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     Several changes of the ground in one frame are stored once (NET-07). The game packs the whole area again for
///     every single one.
/// </summary>
internal static class GroundSaves
{
    private static readonly Action<TerrainComp, bool> Save =
        AccessTools.MethodDelegate<Action<TerrainComp, bool>>(AccessTools.Method(typeof(TerrainComp), "Save"));

    private static readonly Dictionary<TerrainComp, bool> Waiting = new();
    private static bool _saving;

    /// <summary>The game wants to store an area. Expected outcome: true when it may do it now.</summary>
    internal static bool Now(TerrainComp area, bool paintOnly)
    {
        if (!_saving)
        {
            // when the height changed too, all of it has to be stored
            Waiting[area] = paintOnly && (!Waiting.TryGetValue(area, out bool before) || before);
        }

        ModLog.Verbose($"GroundSaves.Now: only paint={paintOnly}, {Waiting.Count} area(s) wait, returns {_saving}");
        return _saving;
    }

    /// <summary>Before the area is looked at in the next frame: stores it.</summary>
    internal static void Flush(TerrainComp area)
    {
        bool waits = Waiting.TryGetValue(area, out bool paintOnly);
        if (waits)
        {
            Waiting.Remove(area);
            _saving = true;
            try
            {
                Save(area, paintOnly);
            }
            finally
            {
                _saving = false;
            }

            NetworkingFeature.Ground.Counter.Count(true);
        }

        if (RuleLog.Due("GroundSaves.Flush", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundSaves.Flush", RuleLog.DetailSeconds, $"GroundSaves.Flush: waited={waits}");
        }
    }

    /// <summary>Switched off or the world ends: nothing may be left behind.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"GroundSaves.Forget: {Waiting.Count} area(s) wait");
        foreach (TerrainComp area in new List<TerrainComp>(Waiting.Keys))
        {
            if (area != null)
            {
                Flush(area);
            }
        }

        Waiting.Clear();
    }
}
