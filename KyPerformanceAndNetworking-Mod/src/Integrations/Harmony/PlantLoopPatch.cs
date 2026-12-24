// PlantLoopPatch.cs - One broken plant does not stop all others from growing (FIX-08).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     One broken plant does not stop all others from growing (FIX-08). The game asks all of them from one endless
///     loop, and an error ends this loop for everybody until the next start of the world.
/// </summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.SUpdate))]
internal static class PlantLoopPatch
{
    internal static Exception Finalizer(Plant __instance, Exception __exception)
    {
        if (__exception != null)
        {
            OneWarning.Say($"Plant {__instance.name}", $"left out - {__exception}");
        }

        FixesFeature.Growth.Counter.Count(__exception != null);
        if (RuleLog.Due("PlantLoopPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlantLoopPatch", RuleLog.DetailSeconds, $"PlantLoopPatch: fault={__exception != null}");
        }

        return null;
    }
}
