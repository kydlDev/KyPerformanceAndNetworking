// SettingsFiles.cs - The settings files of all mods are written once at the start instead of once per setting (STR-21).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.GameStart.Domain;

namespace KyPerformanceAndNetworking.Features.GameStart.Infrastructure;

/// <summary>
///     The settings files of all mods are written once at the start instead of once per setting (STR-21), and only when
///     something is new. A mod with 300 settings writes its file 300 times otherwise. When a mod writes its file itself
///     that happens at once; when it switches the writing per setting on or off, that counts from the main menu on.
///     From there everything is as usual, so values of a server are never held.
/// </summary>
internal static class SettingsFiles
{
    private static readonly Dictionary<ConfigFile, (string Version, bool Writes)> Held = new();
    private static bool _started;

    /// <summary>A mod that is starting opened its file.</summary>
    internal static void Opened(ConfigFile file, BepInPlugin owner)
    {
        bool holds = !_started && file.SaveOnConfigSet;
        if (holds)
        {
            file.SaveOnConfigSet = false;
            Held[file] = (owner?.Version?.ToString() ?? string.Empty, true);
        }

        GameStartFeature.Settings.Counter.Count(holds);
        ModLog.Verbose($"SettingsFiles.Opened: {Path.GetFileName(file.ConfigFilePath)}, holds={holds}");
    }

    /// <summary>
    ///     A mod switches the writing per setting on or off. Expected outcome: what the file gets now; while the mods
    ///     start its wish is kept for later.
    /// </summary>
    internal static bool Wished(ConfigFile file, bool writes)
    {
        bool holds = !_started && Held.ContainsKey(file);
        if (holds)
        {
            Held[file] = (Held[file].Version, writes);
        }

        ModLog.Verbose($"SettingsFiles.Wished: {Path.GetFileName(file.ConfigFilePath)}, {writes}, holds={holds}");
        return writes && !holds;
    }

    /// <summary>The main menu is there, or the feature is switched off.</summary>
    internal static void Finish()
    {
        _started = true;
        int written = Held.Count(one => Write(one.Key, one.Value.Version, one.Value.Writes));
        ModLog.Verbose($"SettingsFiles.Finish: {Held.Count} file(s), {written} written");
        Held.Clear();
    }

    private static bool Write(ConfigFile file, string version, bool writes)
    {
        bool written = false;
        try
        {
            // a mod that switched it off writes its file itself
            file.SaveOnConfigSet = writes;
            if (writes)
            {
                List<(string, string, string)> settings = file.Select(one =>
                    (one.Key.Section, one.Key.Key, one.Value.GetSerializedValue())).ToList();
                string[] lines = File.Exists(file.ConfigFilePath)
                    ? File.ReadAllLines(file.ConfigFilePath)
                    : Array.Empty<string>();
                written = settings.Count > 0 && !SettingsText.SaysAll(lines, version, settings);
            }

            if (written)
            {
                file.Save();
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Could not write {file.ConfigFilePath} - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"SettingsFiles.Write: {Path.GetFileName(file.ConfigFilePath)}, returns {written}");
        return written;
    }
}
