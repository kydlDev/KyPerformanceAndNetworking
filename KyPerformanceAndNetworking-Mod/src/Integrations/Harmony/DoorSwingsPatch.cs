// DoorSwingsPatch.cs - A door opens or closes: the path map below it must be built again (SIM-11).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A door opens or closes: the path map below it must be built again (SIM-11).</summary>
[HarmonyPatch(typeof(Door), "SetState")]
internal static class DoorSwingsPatch
{
    internal static void Postfix(ZNetView ___m_nview)
    {
        try
        {
            PathMaps.Changed(___m_nview);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"DoorSwingsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(CreaturesFeature.Paths, ex);
        }

        if (RuleLog.Due("DoorSwingsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DoorSwingsPatch", RuleLog.DetailSeconds, $"DoorSwingsPatch: {___m_nview.name}");
        }
    }
}
