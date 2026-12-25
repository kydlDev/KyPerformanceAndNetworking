// GrowthPacePatch.cs - A ripe field grows up over many frames instead of a few (SIM-16).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A ripe field grows up over many frames instead of a few (SIM-16).</summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.Grow))]
internal static class GrowthPacePatch
{
    internal static bool Prefix(Plant __instance)
    {
        bool grow = GrowthPace.MayGrow();
        ModLog.Verbose($"GrowthPacePatch: {__instance.name}, returns {grow}");
        return grow;
    }
}
