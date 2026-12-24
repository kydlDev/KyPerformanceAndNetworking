// ThingAppearsPatch.cs - An object appears: the path map below it must be built again (SIM-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>An object appears: the path map below it must be built again (SIM-11).</summary>
[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.AddInstance))]
internal static class ThingAppearsPatch
{
    internal static void Postfix(ZNetView nview)
    {
        try
        {
            PathMaps.Changed(nview);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ThingAppearsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Paths, ex);
        }

        if (RuleLog.Due("ThingAppearsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ThingAppearsPatch", RuleLog.DetailSeconds, $"ThingAppearsPatch: {nview.name}");
        }
    }
}
