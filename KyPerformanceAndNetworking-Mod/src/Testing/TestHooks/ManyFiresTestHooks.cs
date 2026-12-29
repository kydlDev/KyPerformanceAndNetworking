// ManyFiresTestHooks.cs - the DrakesTestLab hooks that switch each part of many fires alone (REN-40).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for many fires (REN-40): each part alone, so pictures and FPS show which one makes the white
///     and which one costs time.
/// </summary>
internal static class ManyFiresTestHooks
{
    private static readonly Dictionary<string, Action<bool>> Parts = new()
    {
        ["light"] = on => FireParts.Light = on,
        ["glow"] = on => FireParts.Glow = on,
        ["flame"] = on => FireParts.Flame = on,
        ["flame of a crowd"] = on => FireParts.FlameOfCrowd = on,
        ["lamp shadow"] = on => FireParts.LampShadow = on,
        ["wood shadow"] = on => FireParts.WoodShadow = on
    };

    /// Softens one part of many fires or not; "all" is every part. Returns what is softened now.
    [TestHook("KyPerformanceAndNetworking.firePart")]
    private static string FirePart(string part, bool on)
    {
        bool all = part == "all";
        if (!all && !Parts.ContainsKey(part))
        {
            throw new ArgumentException($"unknown part {part}");
        }

        foreach (KeyValuePair<string, Action<bool>> one in Parts.Where(one => all || one.Key == part))
        {
            one.Value(on);
        }

        ModLog.Info($"ManyFiresTestHooks.FirePart: {part}={on}, now {FireParts.Text()}");
        return FireParts.Text();
    }

    /// How many fires burn and how much of the nearest, a middle and the farthest one is left. Returns the text.
    [TestHook("KyPerformanceAndNetworking.firesNow")]
    private static string FiresNow()
    {
        string text = CrowdedFires.Text();
        ModLog.Info($"ManyFiresTestHooks.FiresNow: {text}");
        return text;
    }
}
