// BodyAppearsPatch.cs - A body appears (CRW-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Remains.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A body appears (CRW-08).</summary>
[HarmonyPatch(typeof(Ragdoll), "Start")]
internal static class BodyAppearsPatch
{
    internal static void Postfix(Ragdoll __instance)
    {
        Remains.Add(__instance);
        RuleLog.Decision("BodyAppearsPatch", __instance.name);
    }
}
