// SettingTestHooks.cs - the DrakesTestLab hooks that tell what a setting switched on or off.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>DrakesTestLab hooks that tell what a setting switched on or off (user, 2026-12-29).</summary>
internal static class SettingTestHooks
{
    private static readonly Dictionary<string, bool> Before = new();

    /// Remembers which parts of the mod work now. Returns how many.
    [TestHook("KyPerformanceAndNetworking.partsRemember")]
    private static int Remember()
    {
        Before.Clear();
        foreach (FeatureUnit unit in FeatureBook.All)
        {
            Before[unit.Id] = Works(unit);
        }

        return Before.Values.Count(works => works);
    }

    /// How many parts work now and did not then, or the other way round. The log names them.
    [TestHook("KyPerformanceAndNetworking.partsChanged")]
    private static int Changed()
    {
        string[] changed = FeatureBook.All.Where(unit => !Before.TryGetValue(unit.Id, out bool then) ||
                                                         then != Works(unit)).Select(unit => unit.Id).ToArray();
        ModLog.Info($"SettingTestHooks.Changed: {changed.Length} part(s): {string.Join(", ", changed)}");
        return changed.Length;
    }

    private static bool Works(FeatureUnit unit)
    {
        return LifecycleRules.IsAttached(unit.State);
    }
}
