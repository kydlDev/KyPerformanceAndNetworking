// PiecePointedPatch.cs - A piece the player points at with the hammer shows its colour, also inside a block (REN-02).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A piece the player points at with the hammer shows its colour, also inside a block (REN-02).</summary>
// kydl:read-only-observer - the game colours the piece; this only shows single pieces again.
[HarmonyPatch(typeof(WearNTear), nameof(WearNTear.Highlight))]
internal static class PiecePointedPatch
{
    internal static void Prefix(WearNTear __instance)
    {
        FarBuildings.Touched(__instance);
        if (RuleLog.Due("PiecePointedPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PiecePointedPatch", RuleLog.DetailSeconds, $"PiecePointedPatch: {__instance.name}");
        }
    }
}
