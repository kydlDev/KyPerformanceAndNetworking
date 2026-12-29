// TakeAllPatch.cs - Taking everything takes what is in the chest now (FIX-33).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Taking everything takes what is in the chest now (FIX-33).</summary>
[HarmonyPatch(typeof(Container), "RPC_TakeAllResponse")]
internal static class TakeAllPatch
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
            ModLog.Warn($"TakeAllPatch: the game goes on as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(WorldFixes.Contents, ex);
        }

        if (RuleLog.Due("TakeAllPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TakeAllPatch", RuleLog.DetailSeconds, $"TakeAllPatch: {__instance.name}, reads={reads}");
        }
    }
}
