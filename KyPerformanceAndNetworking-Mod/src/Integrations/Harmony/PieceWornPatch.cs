// PieceWornPatch.cs - A piece that looks worn or broken now is seen at once, also inside a block (REN-02).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A piece that looks worn or broken now is seen at once, also inside a block (REN-02).</summary>
// kydl:read-only-observer - the game chooses the model; this only makes the block again.
[HarmonyPatch(typeof(WearNTear), "SetHealthVisual")]
internal static class PieceWornPatch
{
    internal static void Prefix(WearNTear __instance, out (bool New, bool Worn, bool Broken) __state)
    {
        __state = Look(__instance);
        if (RuleLog.Due("PieceWornPatch.Prefix", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceWornPatch.Prefix", RuleLog.DetailSeconds, $"PieceWornPatch.Prefix: {__state}");
        }
    }

    internal static void Postfix(WearNTear __instance, (bool New, bool Worn, bool Broken) __state)
    {
        bool changed = Look(__instance) != __state;
        if (changed)
        {
            FarBuildings.Changed(__instance);
        }

        if (RuleLog.Due("PieceWornPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PieceWornPatch", RuleLog.DetailSeconds, $"PieceWornPatch: {__instance.name}, " +
                                                                   $"changed={changed}");
        }
    }

    private static (bool New, bool Worn, bool Broken) Look(WearNTear piece)
    {
        return RuleLog.Decision("PieceWornPatch.Look", (piece.m_new != null && piece.m_new.activeSelf,
            piece.m_worn != null && piece.m_worn.activeSelf, piece.m_broken != null && piece.m_broken.activeSelf));
    }
}
