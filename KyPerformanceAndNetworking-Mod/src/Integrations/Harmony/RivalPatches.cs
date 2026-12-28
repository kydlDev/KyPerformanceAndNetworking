// RivalPatches.cs - Finds the parts of other mods that replace our game methods, takes them out and puts them back
// (FND-05).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Bootstrap;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Finds the parts of other mods that replace our game methods, takes them out and puts them back (FND-05). Only in
///     memory and only while ours works; the files and settings of the other mod are never touched. Mods of the same
///     author are never moved.
/// </summary>
internal sealed class RivalPatches
{
    private const string OwnFamily = "kydl";
    private static Dictionary<Assembly, int> _shared;

    private readonly HarmonyLib.Harmony _harmony;
    private readonly List<(MethodBase Method, Patch Patch, bool Rewrites)> _moved = new();

    internal RivalPatches(HarmonyLib.Harmony harmony)
    {
        _harmony = harmony;
        ModLog.Verbose($"RivalPatches: made for {harmony.Id}");
    }

    /// <summary>
    ///     A prefix with an answer can replace the method, a transpiler rewrites it; anything else runs beside ours.
    /// </summary>
    internal static Patch[] On(MethodBase method)
    {
        Patches patches = HarmonyLib.Harmony.GetPatchInfo(method);
        Patch[] found = patches == null
            ? Array.Empty<Patch>()
            : patches.Prefixes.Where(patch => patch.PatchMethod.ReturnType == typeof(bool)).Concat(patches.Transpilers)
                .Where(patch => !patch.owner.StartsWith(Plugin.ModGuid)).ToArray();
        ModLog.Verbose($"RivalPatches.On: {method.Name}, returns {found.Length}");
        return found;
    }

    /// <summary>
    ///     How many of our methods the mods of these parts replace, the smallest number of them. Counted once, before
    ///     anything is moved.
    /// </summary>
    internal static int Shared(IEnumerable<Patch> rivals)
    {
        _shared ??= CountAll();
        int result = rivals.Select(rival => IsFamily(rival) ? 0 : CountOf(rival)).DefaultIfEmpty(0).Min();
        ModLog.Verbose($"RivalPatches.Shared: returns {result}");
        return result;
    }

    /// <summary>Expected outcome: true when none of them is left in the method.</summary>
    internal bool Move(MethodBase method, Patch[] rivals)
    {
        Patches patches = HarmonyLib.Harmony.GetPatchInfo(method);
        foreach (Patch rival in rivals)
        {
            _moved.Add((method, rival, patches.Transpilers.Contains(rival)));
            _harmony.Unpatch(method, rival.PatchMethod);
        }

        bool gone = On(method).Length == 0;
        ModLog.Verbose($"RivalPatches.Move: {method.Name}, {rivals.Length} part(s), returns {gone}");
        return gone;
    }

    /// <summary>Everything is where the other mods had put it.</summary>
    internal void PutBack()
    {
        foreach ((MethodBase method, Patch patch, bool rewrites) in _moved)
        {
            var part = new HarmonyMethod(patch.PatchMethod, patch.priority, patch.before, patch.after);
            try
            {
                new HarmonyLib.Harmony(patch.owner).Patch(method, rewrites ? null : part, null,
                    rewrites ? part : null);
            }
            catch (Exception ex)
            {
                ModLog.Warn($"RivalPatches.PutBack: {patch.owner} on {method.Name} - {ex.GetType().FullName}: " +
                            $"{ex.Message}. Restart the game to have it back.");
            }
        }

        ModLog.Verbose($"RivalPatches.PutBack: {_moved.Count} part(s) for {_harmony.Id}");
        _moved.Clear();
    }

    private static bool IsFamily(Patch rival)
    {
        string mod = rival.PatchMethod.DeclaringType?.Assembly.GetName().Name ?? "";
        bool family = mod.IndexOf(OwnFamily, StringComparison.OrdinalIgnoreCase) >= 0 ||
                      rival.owner.IndexOf(OwnFamily, StringComparison.OrdinalIgnoreCase) >= 0;
        ModLog.Verbose($"RivalPatches.IsFamily: {rival.owner}, returns {family}");
        return family;
    }

    private static int CountOf(Patch rival)
    {
        Assembly mod = rival.PatchMethod.DeclaringType?.Assembly;
        int count = mod != null && _shared.TryGetValue(mod, out int known) ? known : 0;
        ModLog.Verbose($"RivalPatches.CountOf: {rival.owner}, returns {count}");
        return count;
    }

    private static Dictionary<Assembly, int> CountAll()
    {
        var counts = new Dictionary<Assembly, int>();
        foreach (MethodBase method in new List<MethodBase>(HarmonyLib.Harmony.GetAllPatchedMethods()).Where(IsOurs))
        {
            foreach (Assembly mod in On(method).Select(patch => patch.PatchMethod.DeclaringType?.Assembly)
                         .Where(mod => mod != null).Distinct())
            {
                counts[mod] = counts.TryGetValue(mod, out int before) ? before + 1 : 1;
            }
        }

        string names = string.Join(", ", counts.Select(one => $"{one.Key.GetName().Name} {one.Value}"));
        ModLog.Info($"Other mods that replace the same game methods: {(names.Length == 0 ? "none" : names)}");
        return counts;
    }

    private static bool IsOurs(MethodBase method)
    {
        bool ours = HarmonyLib.Harmony.GetPatchInfo(method)?.Owners.Any(owner => owner.StartsWith(Plugin.ModGuid)) ==
                    true;
        ModLog.Verbose($"RivalPatches.IsOurs: {method.Name}, returns {ours}");
        return ours;
    }
}
