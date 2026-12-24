// WorldClosedPatch.cs - A world ends: every feature forgets it (FND-04).

using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A world ends: every feature forgets it (FND-04).</summary>
[HarmonyPatch(typeof(ZNet), "OnDestroy")]
internal static class WorldClosedPatch
{
    internal static void Postfix()
    {
        ModLog.Verbose($"WorldClosedPatch: in world before={FeatureBook.InWorld}");
        FeatureBook.WorldClosed();
    }
}
