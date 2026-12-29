// CrashGuard.cs - After a crash of the graphics driver one session goes without our own drawing (REN-04).

using System;
using System.Collections.Generic;
using System.IO;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     After a crash of the graphics driver one session goes without our own drawing (REN-04), and the log says so. A
///     small file marks that our drawing runs; it is empty after a normal end. The next session tries it again.
/// </summary>
internal static class CrashGuard
{
    private const string FileName = "drawing-runs.txt";
    private const string LastLog = "Player-prev.log";
    private const int TailBytes = 65536;
    private static bool? _allows;
    private static bool _marked;

    /// <summary>May our own drawing run in this session? Answered once, at the start of the game.</summary>
    internal static bool Allows()
    {
        if (_allows == null)
        {
            bool wasDrawing = ReadMark();
            _allows = !CrashSigns.DriverFailed(wasDrawing, wasDrawing ? Tail() : new List<string>());
            Mark(false);
            if (_allows == false)
            {
                ModLog.Warn("The graphics driver failed in the last session. This session draws buildings, trees and " +
                            "rocks the game's way; the next one tries our way again.");
            }
        }

        return RuleLog.Decision("CrashGuard.Allows", _allows == true);
    }

    /// <summary>Our drawing runs in a world.</summary>
    internal static void Round(float now)
    {
        if (!_marked)
        {
            Mark(true);
        }

        if (RuleLog.Due("CrashGuard.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("CrashGuard.Round", RuleLog.DetailSeconds, $"CrashGuard.Round: at {now:0}s, {_marked}");
        }
    }

    /// <summary>The world ended in the normal way.</summary>
    internal static void End()
    {
        ModLog.Verbose($"CrashGuard.End: was marked={_marked}");
        if (_marked)
        {
            Mark(false);
        }
    }

    private static bool ReadMark()
    {
        bool marked = false;
        try
        {
            string path = ModCache.File(Plugin.ModName, FileName);
            marked = File.Exists(path) && new FileInfo(path).Length > 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ModLog.Warn($"CrashGuard.ReadMark: goes on without it - {ex.GetType().FullName}: {ex.Message}");
        }

        return RuleLog.Decision("CrashGuard.ReadMark", marked);
    }

    private static void Mark(bool runs)
    {
        _marked = runs;
        try
        {
            File.WriteAllText(ModCache.File(Plugin.ModName, FileName), runs
                ? "Our own drawing runs. Empty after a normal end."
                : "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ModLog.Warn($"CrashGuard.Mark: not marked - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"CrashGuard.Mark: {runs}");
    }

    // the engine keeps the log of the last session beside the new one
    private static List<string> Tail()
    {
        var lines = new List<string>();
        try
        {
            string folder = Path.GetDirectoryName(Application.consoleLogPath);
            string path = string.IsNullOrEmpty(folder) ? null : Path.Combine(folder, LastLog);
            if (path != null && File.Exists(path))
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                file.Seek(-Math.Min(TailBytes, file.Length), SeekOrigin.End);
                using var reader = new StreamReader(file);
                lines.AddRange(reader.ReadToEnd().Split('\n'));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ModLog.Warn($"CrashGuard.Tail: the last log cannot be read - {ex.GetType().FullName}: {ex.Message}");
        }

        return RuleLog.Decision("CrashGuard.Tail", lines);
    }
}
