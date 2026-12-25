// TameHomePatch.cs - A creature that was just tamed no longer guards its old place (OPT-03).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A creature that was just tamed no longer guards its old place (OPT-03). Spawners give theirs a place to stay
///     around, and the game keeps it. Only at this moment: the order to stay is stored in the same value.
/// </summary>
// kydl:read-only-observer - it clears one stored place at the moment of taming; the game moves the animal.
[HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.MakeTame))]
internal static class TameHomePatch
{
    internal static void Postfix(MonsterAI __instance, ZNetView ___m_nview)
    {
        bool forget = ServerChoice.Allows && ___m_nview != null && ___m_nview.IsValid() && ___m_nview.IsOwner();
        if (forget)
        {
            __instance.ResetPatrolPoint();
        }

        GameplayFeature.Home.Counter.Count(forget);
        if (RuleLog.Due("TameHomePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TameHomePatch", RuleLog.DetailSeconds, $"TameHomePatch: {__instance.name}, forget={forget}");
        }
    }
}
