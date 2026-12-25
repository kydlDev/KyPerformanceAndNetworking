// ShieldLossPatch.cs - A magic shield loses only what would hurt the one who wears it (FIX-21).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Domain;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A magic shield loses only what would hurt the one who wears it (FIX-21).</summary>
[HarmonyPatch(typeof(SE_Shield), nameof(SE_Shield.OnDamaged))]
internal static class ShieldLossPatch
{
    // the game takes everything away from the hit, so it is read before
    internal static void Prefix(HitData hit, out float __state)
    {
        float all = hit.GetTotalDamage();
        __state = all - ShieldRules.Loss(all, hit.m_damage.m_chop, hit.m_damage.m_pickaxe);
        GameplayFeature.Shields.Counter.Count(__state > 0f);
        ModLog.Verbose($"ShieldLossPatch: hit={all:0.0}, given back={__state:0.0}");
    }

    internal static void Postfix(ref float ___m_damage, float __state)
    {
        ___m_damage -= __state;
        ModLog.Verbose($"ShieldLossPatch: the shield has lost {___m_damage:0.0}");
    }
}
