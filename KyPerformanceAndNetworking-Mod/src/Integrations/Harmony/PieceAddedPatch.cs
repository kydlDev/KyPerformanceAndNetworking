// PieceAddedPatch.cs - A building piece appeared (FND-01).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A building piece appeared (FND-01).</summary>
[HarmonyPatch(typeof(WearNTear), "Awake")]
internal static class PieceAddedPatch
{
    internal static void Postfix(WearNTear __instance)
    {
        NewPieces.Added(__instance);
        if (RuleLog.Due("PieceAddedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceAddedPatch", RuleLog.DetailSeconds, $"PieceAddedPatch: {__instance.name}");
        }
    }
}
