// WorldTickPatch.cs - Once a frame in a world: the report asks whether it is time (FND-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Once a frame in a world: the report asks whether it is time (FND-08).</summary>
[HarmonyPatch(typeof(ZNetScene), "Update")]
internal static class WorldTickPatch
{
    internal static void Postfix()
    {
        FeatureBook.Tick(Time.unscaledTime);

        if (RuleLog.Due("WorldTickPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorldTickPatch.Postfix", RuleLog.DetailSeconds, $"WorldTickPatch.Postfix: at " +
                                                                           $"{Time.unscaledTime:0.0}s");
        }
    }
}
