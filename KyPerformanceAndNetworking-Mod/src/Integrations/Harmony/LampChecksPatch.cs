// LampChecksPatch.cs - A lamp asks how far away the player is only when he went far enough (FND-17).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A lamp asks how far away the player is only when he went far enough (FND-17).</summary>
[HarmonyPatch(typeof(LightLod), "OnEnable")]
internal static class LampChecksPatch
{
    internal static bool Prefix(LightLod __instance)
    {
        bool bySelf = !LampChecks.Takes(__instance);
        return RuleLog.Decision("LampChecksPatch", bySelf);
    }
}
