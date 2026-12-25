// PieceGonePatch.cs - A building piece goes away (FND-01).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A building piece goes away (FND-01): it fell, was taken down, or is out of reach.</summary>
[HarmonyPatch(typeof(WearNTear), "OnDestroy")]
internal static class PieceGonePatch
{
    internal static void Prefix(WearNTear __instance)
    {
        try
        {
            Changes.PieceIsGone(__instance);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"PieceGonePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(Changes.Pieces, ex);
        }

        if (RuleLog.Due("PieceGonePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceGonePatch", RuleLog.DetailSeconds, $"PieceGonePatch: {__instance.name}");
        }
    }
}
