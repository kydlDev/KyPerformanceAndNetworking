// PathMapPatch.cs - A path map is only built again when something on it changed (SIM-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A path map is only built again when something on it changed (SIM-11).</summary>
[HarmonyPatch(typeof(Pathfinding), "BuildTile")]
internal static class PathMapPatch
{
    internal static bool Prefix(object tile)
    {
        bool run = true;
        try
        {
            run = PathMaps.MustBuild(tile);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PathMapPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Paths, ex);
        }

        if (RuleLog.Due("PathMapPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathMapPatch", RuleLog.DetailSeconds, $"PathMapPatch: returns {run}");
        }

        return run;
    }
}
