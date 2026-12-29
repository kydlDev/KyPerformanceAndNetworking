// LateHitPatch.cs - Is the own player in a dodge, seen from the attacker? (OWN-12)

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Is the own player in a dodge, seen from the attacker (OWN-12)? Only while a blow is judged.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.IsDodgeInvincible))]
internal static class LateHitPatch
{
    internal static void Postfix(Player __instance, ref bool __result)
    {
        bool late = !__result && FairDefence.Delay > 0f && __instance == Player.m_localPlayer &&
                    FairDefence.WasDodged();
        __result = __result || late;
        if (RuleLog.Due("LateHitPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LateHitPatch", RuleLog.DetailSeconds, $"LateHitPatch: late={late}, {__result}");
        }
    }
}
