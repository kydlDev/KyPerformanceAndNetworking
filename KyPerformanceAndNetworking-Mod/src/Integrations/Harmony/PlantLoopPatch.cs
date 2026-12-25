// PlantLoopPatch.cs - Every plant is looked at every ten seconds, and a broken one stops no other (FIX-08).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Domain;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     One broken plant does not stop all others from growing (FIX-08). The game asks all of them from one endless
///     loop, and an error ends this loop for everybody until the next start of the world. Each plant is looked at every
///     ten seconds, as the game means to do: it looks in every round, and never again once a turn came too late.
/// </summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.SUpdate))]
internal static class PlantLoopPatch
{
    internal static bool Prefix(float time, ref float ___m_updateTime)
    {
        bool due = PlantTimes.IsDue(time, ___m_updateTime);
        if (due)
        {
            // the game itself only looks before this time
            ___m_updateTime = time;
        }

        if (RuleLog.Due("PlantLoopPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlantLoopPatch.Prefix", RuleLog.DetailSeconds, $"PlantLoopPatch.Prefix: returns {due}");
        }

        return due;
    }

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
