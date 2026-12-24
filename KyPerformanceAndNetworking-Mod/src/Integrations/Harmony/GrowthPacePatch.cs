// GrowthPacePatch.cs - A ripe field grows up over many frames instead of a few (SIM-16).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A ripe field grows up over many frames instead of a few (SIM-16).</summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.Grow))]
internal static class GrowthPacePatch
{
    internal static bool Prefix(Plant __instance, ref float ___m_updateTime)
    {
        bool grow = GrowthPace.MayGrow(ref ___m_updateTime);
        ModLog.Verbose($"GrowthPacePatch: {__instance.name}, returns {grow}");
        return grow;
    }
}
