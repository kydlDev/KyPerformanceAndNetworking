// PlantLoopPatch.cs - One broken plant does not stop all others from growing (FIX-08).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     One broken plant does not stop all others from growing (FIX-08). The game asks all of them from one endless
///     loop, and an error ends this loop for everybody until the next start of the world. A plant whose turn comes
///     later than ten seconds after the last one is left out for ever, as on a large farm at a low frame rate.
/// </summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.SUpdate))]
internal static class PlantLoopPatch
{
    internal static void Prefix(float time, ref float ___m_updateTime)
    {
        bool late = time > ___m_updateTime;
        if (late)
        {
            ___m_updateTime = time;
        }

        if (RuleLog.Due("PlantLoopPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlantLoopPatch.Prefix", RuleLog.DetailSeconds, $"PlantLoopPatch.Prefix: late={late}");
        }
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
