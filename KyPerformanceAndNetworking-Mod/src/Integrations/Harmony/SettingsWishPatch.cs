// SettingsWishPatch.cs - A mod switches the writing of its settings on again while the game starts (STR-21).

using System;
using BepInEx.Configuration;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A mod switches the writing of its settings on again while the game starts (STR-21).</summary>
[HarmonyPatch(typeof(ConfigFile), nameof(ConfigFile.SaveOnConfigSet), MethodType.Setter)]
internal static class SettingsWishPatch
{
    internal static void Prefix(ConfigFile __instance, ref bool value)
    {
        try
        {
            value = SettingsFiles.Wished(__instance, value);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"SettingsWishPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(GameStartFeature.Settings, ex);
        }

        ModLog.Verbose($"SettingsWishPatch: writes at once={value}");
    }
}
