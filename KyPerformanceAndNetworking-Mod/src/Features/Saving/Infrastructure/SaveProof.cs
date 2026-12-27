// SaveProof.cs - Remembers that our copy of a save was the same as the game's (SAV-17).

using System;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using KydlCore.Common;

namespace KyPerformanceAndNetworking.Features.Saving.Infrastructure;

/// <summary>
///     Remembers that our copy of a save was the same as the game's (SAV-17). The comparison stopped a server for 0.8 s
///     on top of the 1.3 s of the game, once after every start. It holds until the game, this mod or the list of mods
///     that change the same method is another one; then the next save is compared again.
/// </summary>
internal static class SaveProof
{
    private static string FileName => Path.Combine(Paths.CachePath, "KyPerformanceAndNetworking", "save-proof.txt");

    internal static bool IsKnown()
    {
        bool known = false;
        try
        {
            known = File.Exists(FileName) && File.ReadAllText(FileName) == Key();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ModLog.Verbose($"SaveProof.IsKnown: the file cannot be read - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"SaveProof.IsKnown: returns {known}");
        return known;
    }

    internal static void Remember(bool same)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName) ?? Paths.CachePath);
            File.WriteAllText(FileName, same ? Key() : "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ModLog.Verbose($"SaveProof.Remember: the file cannot be written - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"SaveProof.Remember: same={same}");
    }

    // every build of the game and of this mod has a number of its own
    private static string Key()
    {
        Patches patches = Harmony.GetPatchInfo(AccessTools.Method(typeof(ZDOExtraData), "PrepareSave"));
        string others = patches == null ? "" : string.Join(",", patches.Owners.OrderBy(one => one));
        string key = $"{typeof(ZDOMan).Module.ModuleVersionId}|{typeof(SaveProof).Module.ModuleVersionId}|{others}";
        ModLog.Verbose($"SaveProof.Key: returns {key}");
        return key;
    }
}
