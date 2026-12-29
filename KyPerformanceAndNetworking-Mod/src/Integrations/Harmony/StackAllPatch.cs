// StackAllPatch.cs - Stacking adds to what is in the chest now (FIX-33).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Stacking adds to what is in the chest now (FIX-33).</summary>
[HarmonyPatch(typeof(Container), "RPC_StackResponse")]
internal static class StackAllPatch
{
    internal static void Prefix(Container __instance, ZNetView ___m_nview, bool granted)
    {
        bool reads = granted && ___m_nview.IsValid();
        try
        {
            if (reads)
            {
                FreshContent.Read(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"StackAllPatch: the game goes on as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(WorldFixes.Contents, ex);
        }

        if (RuleLog.Due("StackAllPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("StackAllPatch", RuleLog.DetailSeconds, $"StackAllPatch: {__instance.name}, reads={reads}");
        }
    }
}
