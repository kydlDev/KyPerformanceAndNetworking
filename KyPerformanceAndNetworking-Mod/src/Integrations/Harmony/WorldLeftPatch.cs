// WorldLeftPatch.cs - What the game keeps of a world that was left is let go (SAV-08).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What the game keeps of a world that was left is let go (SAV-08).</summary>
[HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.ShutDown))]
internal static class WorldLeftPatch
{
    internal static void Postfix()
    {
        try
        {
            WorldLeft.LetGo();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"WorldLeftPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MemoryFeature.Leaving, ex);
        }

        ModLog.Verbose($"WorldLeftPatch: {ZDOPool.GetPoolSize()} empty record(s) are left");
    }
}
