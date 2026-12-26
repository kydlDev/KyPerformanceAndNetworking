// ShieldCasterPatch.cs - Notes who cast a magic shield (FIX-21).
// kydl:read-only-observer

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Notes who cast a magic shield (FIX-21). The game tells every effect, but a shield does not keep it.
/// </summary>
[HarmonyPatch(typeof(StatusEffect), nameof(StatusEffect.SetAttacker))]
internal static class ShieldCasterPatch
{
    internal static void Postfix(StatusEffect __instance, Character attacker)
    {
        if (__instance is SE_Shield shield && attacker != null)
        {
            ShieldCasters.Cast(shield, attacker);
        }

        ModLog.Verbose($"ShieldCasterPatch: {__instance.name}");
    }
}
