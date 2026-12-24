// ForeignStepsPart.cs - A step of another mod that fails does not take the steps after it with it (FND-15).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KydlCore.Common;
using KydlCore.Integrations.Harmony;
using KyPerformanceAndNetworking.Bootstrap;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Domain;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;
using UnityEngine.SceneManagement;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     A step of another mod that fails does not take the steps after it with it (FND-15). Nothing of the other mod is
///     removed or changed: only its error is caught at the end of its own method, and named once with the mod.
/// </summary>
internal sealed class ForeignStepsPart : IPatchPart
{
    private const string Feature = "FND-15";
    private static readonly Dictionary<MethodBase, string> Owners = new();
    private static readonly HashSet<MethodBase> Named = new();
    private readonly HarmonyLib.Harmony _harmony = new($"{Plugin.ModGuid}.{Feature}");

    public string Name => nameof(ForeignStepsPart);

    // it owns no method of the game: it stands behind methods of other mods
    public IReadOnlyList<string> Methods { get; } = Array.Empty<string>();

    public bool Attach()
    {
        SceneManager.sceneLoaded += SceneLoaded;
        bool attached = GuardAll() > 0;
        ModLog.Verbose($"ForeignStepsPart.Attach: {Owners.Count} step(s) guarded, returns {attached}");
        return attached;
    }

    public bool Detach()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        bool removed = KyPatches.Remove(_harmony);
        Owners.Clear();
        Named.Clear();
        ModLog.Verbose($"ForeignStepsPart.Detach: returns {removed}");
        return removed;
    }

    public string FindRival()
    {
        return RuleLog.Decision("ForeignStepsPart.FindRival", (string)null);
    }

    // the menu: all mods have started; the world: some add their steps only then
    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ModLog.Verbose($"ForeignStepsPart.SceneLoaded: {scene.name}, {mode}");
        GuardAll();
    }

    // expected outcome: how many of the places the game has
    private int GuardAll()
    {
        int before = Owners.Count;
        int found = 0;
        foreach (string place in GuardedSteps.Places)
        {
            string[] parts = place.Split('.');
            MethodBase method = AccessTools.DeclaredMethod(AccessTools.TypeByName(parts[0]), parts[1]);
            if (method != null)
            {
                found++;
                Guard(method);
            }
        }

        ModLog.Verbose($"ForeignStepsPart.GuardAll: {Owners.Count - before} new of {Owners.Count} step(s), returns " +
                       $"{found} of {GuardedSteps.Places.Count} place(s)");
        return found;
    }

    /// <summary>Expected outcome: every step of another mod before or after this method may fail alone.</summary>
    internal int Guard(MethodBase method)
    {
        Patches patches = HarmonyLib.Harmony.GetPatchInfo(method);
        List<Patch> steps = patches == null
            ? new List<Patch>()
            : patches.Prefixes.Concat(patches.Postfixes).Where(step =>
                !Owners.ContainsKey(step.PatchMethod) && step.PatchMethod.ReturnType.IsValueType &&
                GuardedSteps.MayGuard(step.owner, Plugin.ModGuid, step.PatchMethod.Name)).ToList();
        int guarded = steps.Count(step => GuardOne(step, method));
        if (guarded > 0)
        {
            // small steps are compiled right into the game's method: it is built again, with nothing of ours in it
            _harmony.Patch(method);
        }

        ModLog.Verbose($"ForeignStepsPart.Guard: {method.Name}, returns {guarded} of {steps.Count}");
        return guarded;
    }

    private bool GuardOne(Patch step, MethodBase method)
    {
        bool guarded = false;
        try
        {
            // a step with an answer decides whether the game's own method runs: after an error it does
            bool answers = step.PatchMethod.ReturnType == typeof(bool);
            if (answers || step.PatchMethod.ReturnType == typeof(void))
            {
                string name = answers ? nameof(CaughtWithAnswer) : nameof(Caught);
                _harmony.Patch(step.PatchMethod,
                    finalizer: new HarmonyMethod(AccessTools.Method(typeof(ForeignStepsPart), name)));
                Owners[step.PatchMethod] = $"{step.owner} in {method.DeclaringType?.Name}.{method.Name}";
                guarded = true;
            }
        }
        catch (Exception ex)
        {
            ModLog.Verbose($"ForeignStepsPart.GuardOne: {step.owner} - {ex.GetType().FullName}: {ex.Message}");
        }

        ModLog.Verbose($"ForeignStepsPart.GuardOne: {step.owner}, {step.PatchMethod.Name}, returns {guarded}");
        return guarded;
    }

    private static Exception Caught(Exception __exception, MethodBase __originalMethod)
    {
        return RuleLog.Decision("ForeignStepsPart.Caught", Tell(__exception, __originalMethod));
    }

    private static Exception CaughtWithAnswer(Exception __exception, MethodBase __originalMethod, ref bool __result)
    {
        __result = __exception != null || __result;
        if (RuleLog.Due("ForeignStepsPart.CaughtWithAnswer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ForeignStepsPart.CaughtWithAnswer", RuleLog.DetailSeconds,
                $"ForeignStepsPart.CaughtWithAnswer: {__originalMethod.Name}, the game's method runs={__result}");
        }

        return Tell(__exception, __originalMethod);
    }

    // expected outcome: always null, which means that the error ends here
    private static Exception Tell(Exception error, MethodBase step)
    {
        GameStartFeature.Foreign.Counter.Count(error != null);
        if (error != null && Named.Add(step))
        {
            string owner = Owners.TryGetValue(step, out string known) ? known : "another mod";
            ModLog.Warn($"The mod {owner} failed ({step.DeclaringType?.FullName}.{step.Name}). Everything after it " +
                        $"goes on, but that mod may not work. Please tell its author: {error}");
        }

        if (RuleLog.Due("ForeignStepsPart.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ForeignStepsPart.Tell", RuleLog.DetailSeconds,
                $"ForeignStepsPart.Tell: {step.Name}, failed={error != null}, returns nothing");
        }

        return null;
    }
}
