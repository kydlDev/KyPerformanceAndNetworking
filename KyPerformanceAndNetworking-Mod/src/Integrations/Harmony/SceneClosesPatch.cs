// SceneClosesPatch.cs - What still waits is done before the world closes (EXT-02).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.MassActions.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>What still waits is done before the world closes (EXT-02).</summary>
[HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Shutdown))]
internal static class SceneClosesPatch
{
    internal static void Prefix()
    {
        try
        {
            MassActions.Finish();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SceneClosesPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(MassActionsFeature.Turns, ex);
        }

        ModLog.Verbose($"SceneClosesPatch: inside={MassActions.IsInside}");
    }
}
