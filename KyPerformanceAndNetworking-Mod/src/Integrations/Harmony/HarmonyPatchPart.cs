// HarmonyPatchPart.cs - One Harmony patch class of a feature that can be attached and removed by itself (FND-04).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     One Harmony patch class of a feature that can be attached and removed by itself (FND-04). It has a Harmony
///     instance of its own, so removing it never touches another feature or another mod.
/// </summary>
internal sealed class HarmonyPatchPart : IPatchPart
{
    private readonly string _consequence;
    private readonly HarmonyLib.Harmony _harmony;
    private readonly Type _patchClass;

    /// <param name="feature">The plan's ID of the feature, for example NET-01.</param>
    /// <param name="patchClass">The class with the patch.</param>
    /// <param name="consequence">What the player misses when it fails, for the error line.</param>
    /// <param name="methods">The game methods it patches, as Class.Method.</param>
    internal HarmonyPatchPart(string feature, Type patchClass, string consequence, params string[] methods)
    {
        _patchClass = patchClass;
        _consequence = consequence;
        _harmony = new HarmonyLib.Harmony($"{Plugin.ModGuid}.{feature}.{patchClass.Name}");
        Methods = methods;
        ModLog.Verbose($"HarmonyPatchPart: {_harmony.Id} for {string.Join(", ", methods)}");
    }

    /// <summary>
    ///     The patch adds something and leaves the game's own work alone, so another mod on the same method is no
    ///     reason to stand down.
    /// </summary>
    internal bool WorksBesideOthers { get; set; }

    public string Name => _patchClass.Name;

    public IReadOnlyList<string> Methods { get; }

    public bool Attach()
    {
        bool attached = KyPatches.Apply(_harmony, _patchClass, _consequence);
        ModLog.Verbose($"HarmonyPatchPart.Attach: {_harmony.Id} returns {attached}");
        return attached;
    }

    public bool Detach()
    {
        bool removed = KyPatches.Remove(_harmony);
        ModLog.Verbose($"HarmonyPatchPart.Detach: {_harmony.Id} returns {removed}");
        return removed;
    }

    public string FindRival()
    {
        string rival = WorksBesideOthers
            ? null
            : _harmony.GetPatchedMethods().Select(RivalOf).FirstOrDefault(found => found != null);
        ModLog.Verbose($"HarmonyPatchPart.FindRival: {_harmony.Id} returns {rival ?? "<none>"}");
        return rival;
    }

    // a prefix with an answer can replace the method, a transpiler rewrites it; anything else runs beside ours
    private static string RivalOf(MethodBase method)
    {
        Patches patches = HarmonyLib.Harmony.GetPatchInfo(method);
        Patch rival = patches.Prefixes.Where(patch => patch.PatchMethod.ReturnType == typeof(bool))
            .Concat(patches.Transpilers).FirstOrDefault(patch => !patch.owner.StartsWith(Plugin.ModGuid));
        string found = rival == null ? null : $"{rival.owner} changes {method.DeclaringType?.Name}.{method.Name}";
        ModLog.Verbose($"HarmonyPatchPart.RivalOf: {method.Name}, returns {found ?? "<none>"}");
        return found;
    }
}
