// SupportLoopPatch.cs - One broken rock or log does not stop all plants from growing (FIX-08).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     One broken rock or log does not stop all plants from growing (FIX-08). The game asks all of them from one
///     endless loop, and an error ends this loop for everybody until the next start of the world.
/// </summary>
[HarmonyPatch(typeof(StaticPhysics), nameof(StaticPhysics.SUpdate))]
internal static class SupportLoopPatch
{
    internal static Exception Finalizer(StaticPhysics __instance, Exception __exception)
    {
        if (__exception != null)
        {
            OneWarning.Say($"StaticPhysics {__instance.name}", $"left out - {__exception}");
        }

        FixesFeature.Growth.Counter.Count(__exception != null);
        if (RuleLog.Due("SupportLoopPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SupportLoopPatch", RuleLog.DetailSeconds, $"SupportLoopPatch: fault={__exception != null}");
        }

        return null;
    }
}
