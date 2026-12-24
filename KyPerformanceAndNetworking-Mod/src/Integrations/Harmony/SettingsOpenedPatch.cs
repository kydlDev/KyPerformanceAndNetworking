// SettingsOpenedPatch.cs - The settings files of all mods are written once at the start (STR-21).

using System;
using HarmonyLib;
using KydlCore.Common;
using BepInEx;
using BepInEx.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>The settings files of all mods are written once at the start (STR-21).</summary>
[HarmonyPatch(typeof(ConfigFile), MethodType.Constructor, typeof(string), typeof(bool), typeof(BepInPlugin))]
internal static class SettingsOpenedPatch
{
    internal static void Postfix(ConfigFile __instance, BepInPlugin ownerMetadata)
    {
        try
        {
            SettingsFiles.Opened(__instance, ownerMetadata);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SettingsOpenedPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameStartFeature.Settings, ex);
        }

        ModLog.Verbose($"SettingsOpenedPatch: writes at once={__instance.SaveOnConfigSet}");
    }
}
