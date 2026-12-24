// LureNoticePatch.cs - A player tells the others which love potion he drank (OPT-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A player tells the others which love potion he drank (OPT-01).</summary>
[HarmonyPatch(typeof(SpawnSystem), "UpdateSpawning")]
internal static class LureNoticePatch
{
    internal static void Prefix()
    {
        try
        {
            Lures.Publish();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"LureNoticePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameplayFeature.Potion, ex);
        }
    }
}
