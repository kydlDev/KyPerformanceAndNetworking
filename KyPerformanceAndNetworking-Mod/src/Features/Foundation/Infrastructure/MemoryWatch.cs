// MemoryWatch.cs - How much memory the game uses, once a minute (SAV-14).

using System;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;
using UnityEngine.Profiling;

namespace KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

/// <summary>
///     How much memory the game uses, once a minute (SAV-14). A line that rises for hours shows something that is never
///     released.
/// </summary>
internal static class MemoryWatch
{
    private const long Megabyte = 1024L * 1024L;

    /// <summary>Cheap numbers for every minute.</summary>
    internal static string Text()
    {
        int records = ZDOMan.instance == null ? 0 : ZDOMan.instance.NrOfObjects();
        int objects = ZNetScene.instance == null ? 0 : ZNetScene.instance.NrOfInstances();
        string text = $"memory {GC.GetTotalMemory(false) / Megabyte} of {Profiler.GetMonoHeapSizeLong() / Megabyte} " +
                      $"MB for the game's code, {Profiler.GetTotalAllocatedMemoryLong() / Megabyte} MB for the " +
                      $"engine, {records} records, {objects} objects";
        ModLog.Verbose($"MemoryWatch.Text: {text}");
        return text;
    }

    /// <summary>Counts every model and picture; it takes a moment, so only for the detailed log.</summary>
    internal static void Count()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"MemoryWatch.Count: {Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, " +
                           $"{Resources.FindObjectsOfTypeAll<Material>().Length} materials, " +
                           $"{Resources.FindObjectsOfTypeAll<Texture>().Length} textures");
        }
    }
}
