// ChestOpensPatch.cs - A chest reads its content before it opens (FIX-33).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A chest reads its content before it opens (FIX-33).</summary>
[HarmonyPatch(typeof(Container), nameof(Container.SetInUse))]
internal static class ChestOpensPatch
{
    internal static void Prefix(Container __instance, ZNetView ___m_nview, bool ___m_inUse,
        bool inUse)
    {
        bool reads = inUse && !___m_inUse && ___m_nview.IsValid() && ___m_nview.IsOwner();
        try
        {
            if (reads)
            {
                FreshContent.Read(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ChestOpensPatch: the game goes on as usual - {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(WorldFixes.Contents, ex);
        }

        if (RuleLog.Due("ChestOpensPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ChestOpensPatch", RuleLog.DetailSeconds, $"ChestOpensPatch: {__instance.name}, " +
                                                                    $"reads={reads}");
        }
    }
}
