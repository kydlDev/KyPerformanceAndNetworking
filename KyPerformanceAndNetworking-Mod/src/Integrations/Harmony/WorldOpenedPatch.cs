// WorldOpenedPatch.cs - A world starts: every mod has loaded, so other mods with the same job can be found (FND-05).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A world starts: every mod has loaded, so other mods with the same job can be found (FND-05).</summary>
[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class WorldOpenedPatch
{
    [HarmonyPriority(Priority.Last)]
    internal static void Postfix()
    {
        ModLog.Verbose($"WorldOpenedPatch: in world before={FeatureBook.InWorld}");
        FeatureBook.WorldOpened();
    }
}
