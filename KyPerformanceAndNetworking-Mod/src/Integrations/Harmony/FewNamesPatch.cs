// FewNamesPatch.cs - Only the nearest players have their name above their head (CRW-06).

// kydl:read-only-observer - it only says whose name is shown.

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Remains.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Only the nearest players have their name above their head (CRW-06).</summary>
[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class FewNamesPatch
{
    internal static void Postfix(Character c, ref bool __result)
    {
        __result = FewNames.IsNamed(c, __result);
        RuleLog.Decision("FewNamesPatch", __result);
    }
}
