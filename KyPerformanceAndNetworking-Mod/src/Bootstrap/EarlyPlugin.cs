// EarlyPlugin.cs - The part of this mod that starts before the other mods, for a faster game start (SAV-16, STR-21).

using System;
using System.IO;
using BepInEx;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Bootstrap;

/// <summary>
///     The part of this mod that starts before the other mods, for a faster game start (SAV-16, STR-21). BepInEx starts
///     mods in the order of their IDs, so this one begins with two lines. The mod itself keeps its ID: the name of its
///     settings file and its page in the F6 menu depend on it. Here only KydlCore is there, and no setting of ours is
///     bound yet, so the file is read as text.
/// </summary>
[BepInPlugin(EarlyGuid, EarlyName, Plugin.ModVersion)]
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
public sealed class EarlyPlugin : BaseUnityPlugin
{
    internal const string EarlyGuid = "__kydldev." + Plugin.ModName;
    internal const string EarlyName = Plugin.ModName + " Early Start";

    private static bool _debug;

    private void Awake()
    {
        ModLog.Init(Logger, Plugin.ModName, () => _debug);
        string[] lines = ReadSettings();
        _debug = SettingsText.Choice(lines, "DebugLog", "Enable", false);
        RuleLog.Connect(ModLog.Verbose, _debug ? () => true : null);
        bool on = SettingsText.Choice(lines, "General", "Enable Mod", true);
        bool memory = on && SettingsText.Choice(lines, "General", "Enable Calmer Memory Cleanup", true);
        bool files = on && SettingsText.Choice(lines, "Game start", "Write Settings Files Once", true);
        if (memory)
        {
            StartGarbage.Begin(Time.realtimeSinceStartup);
        }

        if (files)
        {
            GameStartFeature.Settings.Wanted = true;
            GameStartFeature.Settings.Signal(FeatureSignal.SwitchedOn, "before the other mods");
        }

        enabled = StartGarbage.IsHolding;
        ModLog.Info($"Early start: memory waits={StartGarbage.IsHolding}, settings files wait={files}");
    }

    private void Update()
    {
        FejdStartup menu = FejdStartup.instance;
        bool shown = menu != null && menu.m_mainMenu != null && menu.m_mainMenu.activeInHierarchy;
        enabled = !StartGarbage.IsOver(shown, ZNet.instance != null, Time.realtimeSinceStartup);
        if (RuleLog.Due("EarlyPlugin.Update", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EarlyPlugin.Update", RuleLog.DetailSeconds,
                $"EarlyPlugin.Update: menu={shown}, goes on={enabled}");
        }
    }

    private void OnDestroy()
    {
        StartGarbage.End("the mod was unloaded");
        ModLog.Verbose($"EarlyPlugin.OnDestroy: holds={StartGarbage.IsHolding}");
    }

    // without a file, or when it cannot be read, a new player's values count
    private static string[] ReadSettings()
    {
        string[] lines = Array.Empty<string>();
        try
        {
            string path = Path.Combine(Paths.ConfigPath, Plugin.ModGuid + ".cfg");
            lines = File.Exists(path) ? File.ReadAllLines(path) : lines;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Could not read the settings before the start - {ex.GetType().FullName}: {ex.Message}");
        }

        return RuleLog.Decision("EarlyPlugin.ReadSettings", lines);
    }
}
