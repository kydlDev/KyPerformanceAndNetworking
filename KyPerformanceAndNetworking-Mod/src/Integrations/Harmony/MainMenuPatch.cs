// MainMenuPatch.cs - The main menu is there: all mods have started (STR-21).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The main menu is there: all mods have started (STR-21).</summary>
[HarmonyPatch(typeof(FejdStartup), "Awake")]
internal static class MainMenuPatch
{
    internal static void Prefix()
    {
        try
        {
            SettingsFiles.Finish();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MainMenuPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameStartFeature.Settings, ex);
        }

        ModLog.Verbose($"MainMenuPatch: in world={FeatureBook.InWorld}");
    }
}
