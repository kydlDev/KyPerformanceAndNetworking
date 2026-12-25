// ShieldBreakPatch.cs - The caster gets the skill when a magic shield breaks (FIX-21).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The caster gets the skill when a magic shield breaks (FIX-21).</summary>
[HarmonyPatch(typeof(SE_Shield), nameof(SE_Shield.IsDone))]
internal static class ShieldBreakPatch
{
    internal static void Prefix(SE_Shield __instance, float ___m_damage, float ___m_totalAbsorbDamage)
    {
        bool breaks = ___m_damage > ___m_totalAbsorbDamage &&
                      __instance.m_levelUpSkillOnBreak != Skills.SkillType.None;
        if (breaks && ShieldCasters.Tell(__instance))
        {
            // this is the copy of one shield, and it ends now
            __instance.m_levelUpSkillOnBreak = Skills.SkillType.None;
        }

        if (RuleLog.Due("ShieldBreakPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ShieldBreakPatch", RuleLog.DetailSeconds, $"ShieldBreakPatch: breaks={breaks}, " +
                                                                     $"lost={___m_damage:0.0}");
        }
    }
}
