// ThingGoesPatch.cs - An object goes away: the path map below it must be built again (SIM-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An object goes away: the path map below it must be built again (SIM-11).</summary>
[HarmonyPatch(typeof(ZNetView), "OnDestroy")]
internal static class ThingGoesPatch
{
    internal static void Postfix(ZNetView __instance)
    {
        try
        {
            PathMaps.Changed(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ThingGoesPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Paths, ex);
        }

        if (RuleLog.Due("ThingGoesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ThingGoesPatch", RuleLog.DetailSeconds, $"ThingGoesPatch: {__instance.name}");
        }
    }
}
