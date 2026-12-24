// ItemPilesPatch.cs - Equal items that lie together on the ground become one stack (SIM-19).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Equal items that lie together on the ground become one stack (SIM-19).</summary>
[HarmonyPatch(typeof(ItemDrop), "SlowUpdate")]
internal static class ItemPilesPatch
{
    internal static void Postfix(ItemDrop __instance)
    {
        bool allowed = ServerChoice.Allows;
        try
        {
            if (allowed)
            {
                ItemPiles.Gather(__instance);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ItemPilesPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Piles, ex);
        }

        if (RuleLog.Due("ItemPilesPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ItemPilesPatch", RuleLog.DetailSeconds, $"ItemPilesPatch: allowed={allowed}");
        }
    }
}
