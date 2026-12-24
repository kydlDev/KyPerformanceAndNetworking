// MissingModsPatch.cs - Objects of a mod that is missing stay in the world (SAV-06).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Objects of a mod that is missing stay in the world (SAV-06). Only a server deletes them.</summary>
[HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
internal static class MissingModsPatch
{
    internal static void Prefix(ZNetScene __instance, List<ZDO> currentNearObjects, List<ZDO> currentDistantObjects)
    {
        int kept = 0;
        try
        {
            kept = ZNet.instance.IsServer()
                ? MissingMods.TakeOut(__instance, currentNearObjects) +
                  MissingMods.TakeOut(__instance, currentDistantObjects)
                : 0;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MissingModsPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MissingModsFeature.Kept, ex);
        }

        if (RuleLog.Due("MissingModsPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MissingModsPatch", RuleLog.DetailSeconds, $"MissingModsPatch: {kept} kept");
        }
    }
}
