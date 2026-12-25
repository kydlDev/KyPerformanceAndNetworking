// HerdPartsTestHooks.cs - the DrakesTestLab hook that switches one part of a herd off, to see what it costs.

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hook that switches one part of a herd off, to see what it costs (user 2026-12-25: 80 tame loxes
///     ran at 2 to 10 frames a second). The difference to "nothing" is the cost of that part.
/// </summary>
internal static class HerdPartsTestHooks
{
    private static readonly List<Action> Undo = new();

    /// Switches one part off and everything else on again. "nothing" switches all of it on. Returns what was changed.
    [TestHook("KyPerformanceAndNetworking.herdWithout")]
    private static string HerdWithout(string part)
    {
        return Without(part, FarHerdTestHooks.Objects());
    }

    /// The same for all animals around the player, or "only Wolf" switches one kind off. Returns what was changed.
    [TestHook("KyPerformanceAndNetworking.animalsWithout")]
    private static string AnimalsWithout(string part)
    {
        List<GameObject> all = Character.GetAllCharacters().Where(one => !one.IsPlayer())
            .Select(one => one.gameObject).ToList();
        string kind = part.Replace("only ", "");
        return kind == part
            ? Without(part, all)
            : Without("all", all.Where(one => one.name.StartsWith(kind)).ToList());
    }

    private static string Without(string part, List<GameObject> herd)
    {
        Undo.ForEach(step => step());
        Undo.Clear();
        int changed = part switch
        {
            "nothing" => 0,
            "drawing" => Off<Renderer>(herd, one => !one.forceRenderingOff, (one, off) => one.forceRenderingOff = off),
            "animation" => Off<Animator>(herd, one => one.enabled, (one, off) => one.enabled = !off),
            "thinking" => Off<BaseAI>(herd, one => one.enabled, (one, off) => one.enabled = !off),
            "bumping" => NoBumping(herd),
            "paths" => Off<Pathfinding>(new List<GameObject> { Pathfinding.instance.gameObject },
                one => one.enabled, (one, off) => one.enabled = !off),
            "loxes" => Off(herd.Where(one => one.name.StartsWith("Lox")).ToList()),
            "all" => Off(herd),
            _ => throw new ArgumentException($"unknown part {part}")
        };
        ModLog.Info($"HerdPartsTestHooks.HerdWithout: {part}, {herd.Count} animal(s), {changed} changed");
        return $"without {part}: {changed}";
    }

    /// How many animals of the herd the engine animates now, and how many figures the mod does.
    [TestHook("KyPerformanceAndNetworking.herdAnimated")]
    private static string HerdAnimated()
    {
        int engine = FarHerdTestHooks.Objects().Select(one => one.GetComponentInChildren<Animator>())
            .Count(body => body != null && body.enabled);
        return $"engine {engine}, mod {FarFigures.Slowed}";
    }

    /// How many figures the mod animates now.
    [TestHook("KyPerformanceAndNetworking.figuresSlowed")]
    private static int FiguresSlowed()
    {
        return FarFigures.Slowed;
    }

    private static int Off<T>(List<GameObject> herd, Func<T, bool> isOn, Action<T, bool> set) where T : Component
    {
        List<T> parts = herd.SelectMany(one => one.GetComponentsInChildren<T>()).Where(isOn).ToList();
        parts.ForEach(one => set(one, true));
        Undo.Add(() => parts.Where(one => one != null).ToList().ForEach(one => set(one, false)));
        return parts.Count;
    }

    private static int Off(List<GameObject> herd)
    {
        herd.ForEach(one => one.SetActive(false));
        Undo.Add(() => herd.Where(one => one != null).ToList().ForEach(one => one.SetActive(true)));
        return herd.Count;
    }

    // creatures no longer touch each other, but they still touch the ground and the walls
    private static int NoBumping(List<GameObject> herd)
    {
        List<int> layers = herd.SelectMany(one => one.GetComponentsInChildren<Collider>())
            .Select(one => one.gameObject.layer).Distinct().ToList();
        int changed = 0;
        foreach (int one in layers)
        {
            foreach (int other in layers.Where(layer => layer >= one && !Physics.GetIgnoreLayerCollision(one, layer)))
            {
                Physics.IgnoreLayerCollision(one, other, true);
                Undo.Add(() => Physics.IgnoreLayerCollision(one, other, false));
                changed++;
            }
        }

        return changed;
    }
}
