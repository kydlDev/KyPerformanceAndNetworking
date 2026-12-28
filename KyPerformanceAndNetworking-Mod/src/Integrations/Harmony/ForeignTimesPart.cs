// ForeignTimesPart.cs - Measures how long the steps of other mods take in every frame (OWN-10).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.SlowFrames.Domain;
using KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     Measures how long the steps of other mods take in every frame (OWN-10): what each of them does by itself once a
///     frame. Nothing of a mod is changed; two clocks stand around its method while the setting is on.
/// </summary>
internal sealed class ForeignTimesPart : IPatchPart
{
    private const string Feature = "OWN-10b";
    private const double MsPerSecond = 1000d;
    private static readonly Dictionary<MethodBase, string> Owners = new();
    private static int _mainThread;
    private readonly HarmonyLib.Harmony _harmony = new($"{Plugin.ModGuid}.{Feature}");

    public string Name => nameof(ForeignTimesPart);

    // it owns no method of the game: it stands around methods of other mods
    public IReadOnlyList<string> Methods { get; } = Array.Empty<string>();

    public bool Attach()
    {
        NoteThread();
        int found = Chainloader.PluginInfos.Values
            .Where(mod => mod.Instance != null && WatchedMods.Watches(mod.Metadata.GUID, Plugin.ModGuid)).Sum(Watch);
        bool attached = Owners.Count >= found;
        ModLog.Info($"Slow frames: {found} step(s) of other mods are watched, all of them={attached}.");
        return attached;
    }

    private static void NoteThread()
    {
        _mainThread = Environment.CurrentManagedThreadId;
        ModLog.Verbose($"ForeignTimesPart.NoteThread: {_mainThread}");
    }

    public bool Detach()
    {
        bool removed = KyPatches.Remove(_harmony);
        Owners.Clear();
        ModLog.Verbose($"ForeignTimesPart.Detach: {Owners.Count} step(s) left, returns {removed}");
        return removed;
    }

    public string FindRival()
    {
        return RuleLog.Decision("ForeignTimesPart.FindRival", (string)null);
    }

    // expected outcome: how many methods of this mod run once a frame by themselves
    private int Watch(PluginInfo mod)
    {
        var steps = TypesOf(mod).Where(type => typeof(MonoBehaviour).IsAssignableFrom(type) && !type.IsAbstract &&
                                               !type.ContainsGenericParameters)
            .SelectMany(type => WatchedMods.Steps.Select(step =>
                AccessTools.DeclaredMethod(type, step, Type.EmptyTypes)))
            .Where(method => method != null && method.ReturnType == typeof(void) && !Owners.ContainsKey(method))
            .ToList();
        int watched = steps.Count(method => WatchOne(method, mod.Metadata.Name));
        ModLog.Verbose($"ForeignTimesPart.Watch: {mod.Metadata.Name}, returns {watched}");
        return watched;
    }

    private bool WatchOne(MethodBase method, string mod)
    {
        bool watched = false;
        try
        {
            _harmony.Patch(method, new HarmonyMethod(AccessTools.Method(typeof(ForeignTimesPart), nameof(Begins))),
                finalizer: new HarmonyMethod(AccessTools.Method(typeof(ForeignTimesPart), nameof(Ends))));
            Owners[method] = $"{mod} ({method.DeclaringType?.Name}.{method.Name})";
            watched = true;
        }
        catch (Exception ex)
        {
            ModLog.Verbose($"ForeignTimesPart.WatchOne: {mod} - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"ForeignTimesPart.WatchOne: {mod}, {method.Name}, returns {watched}");
        return watched;
    }

    // a mod made for another one that is missing cannot tell all its types
    private static IEnumerable<Type> TypesOf(PluginInfo mod)
    {
        Type[] types;
        try
        {
            types = mod.Instance.GetType().Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            ModLog.Verbose($"ForeignTimesPart.TypesOf: {mod.Metadata.Name} - {ex.GetType().FullName}: {ex.Message}");
            types = ex.Types.Where(type => type != null).ToArray();
        }

        ModLog.Verbose($"ForeignTimesPart.TypesOf: {mod.Metadata.Name}, returns {types.Length}");
        return types;
    }

    private static void Begins(out long __state)
    {
        __state = Stopwatch.GetTimestamp();
        if (RuleLog.Due("ForeignTimesPart.Begins", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ForeignTimesPart.Begins", RuleLog.DetailSeconds, $"ForeignTimesPart.Begins: {__state}");
        }
    }

    // a finalizer without an answer lets an error of the mod go on as before
    private static void Ends(MethodBase __originalMethod, long __state)
    {
        double ms = (Stopwatch.GetTimestamp() - __state) * MsPerSecond / Stopwatch.Frequency;
        if (Environment.CurrentManagedThreadId == _mainThread &&
            Owners.TryGetValue(__originalMethod, out string owner))
        {
            SlowCauses.Ran(owner, ms);
        }

        if (RuleLog.Due("ForeignTimesPart.Ends", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ForeignTimesPart.Ends", RuleLog.DetailSeconds, $"ForeignTimesPart.Ends: {ms:0.00}ms");
        }
    }
}
