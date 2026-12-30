// ChestStoredPatch.cs - A chest that is stored with old content is noticed (FIX-33b).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A chest that is stored with old content is noticed (FIX-33b). It is stored as in the game.</summary>
[HarmonyPatch(typeof(Container), "Save")]
internal static class ChestStoredPatch
{
    internal static void Prefix(Container __instance)
    {
        bool old = false;
        try
        {
            old = ClosedChests.IsOld(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ChestStoredPatch: nobody looks - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(ClosedChestsFeature.Closed, ex);
        }

        if (RuleLog.Due("ChestStoredPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChestStoredPatch.Prefix", RuleLog.DetailSeconds,
                $"ChestStoredPatch.Prefix: {__instance.name}, old={old}");
        }
    }

    internal static void Postfix(Container __instance)
    {
        ClosedChests.See(__instance);
        if (RuleLog.Due("ChestStoredPatch.Postfix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChestStoredPatch.Postfix", RuleLog.DetailSeconds,
                $"ChestStoredPatch.Postfix: {__instance.name}");
        }
    }
}
