// GraveAppearsPatch.cs - A grave appears (CRW-08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Remains.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A grave appears (CRW-08).</summary>
[HarmonyPatch(typeof(TombStone), "Awake")]
internal static class GraveAppearsPatch
{
    internal static void Postfix(TombStone __instance)
    {
        Remains.Add(__instance);
        RuleLog.Decision("GraveAppearsPatch", __instance.name);
    }
}
