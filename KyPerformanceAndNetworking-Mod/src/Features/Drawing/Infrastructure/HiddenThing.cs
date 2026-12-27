// HiddenThing.cs - One piece of furniture, lamp or fire that may be behind walls (REN-05).

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Furniture, a lamp or a fire that may be behind walls (REN-05). Its light always stays on.</summary>
internal sealed class HiddenThing
{
    private readonly List<(Renderer Part, ShadowCastingMode Mode)> _left = new();
    private readonly Piece _piece;
    private Renderer[] _parts;

    internal HiddenThing(Piece piece)
    {
        _piece = piece;
        if (RuleLog.Due("HiddenThing", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThing", RuleLog.DetailSeconds, $"HiddenThing: {piece.name}");
        }
    }

    internal bool IsThere => _piece != null;

    internal bool IsHidden { get; private set; }

    internal Bounds Box { get; private set; }

    /// <summary>Its number in the search; -1 until it takes part.</summary>
    internal int Number { get; set; } = -1;

    /// <summary>Its place in the list of all things; -1 when it was taken out.</summary>
    internal int Place { get; set; } = -1;

    /// <summary>
    ///     What it is made of now: a fire was lit, a thing was put on a stand. Expected outcome: false when nothing of
    ///     it is drawn.
    /// </summary>
    internal bool Measure()
    {
        _parts = _piece.GetComponentsInChildren<Renderer>(false);
        bool any = false;
        foreach (Renderer part in _parts.Where(IsDrawn))
        {
            Bounds box = Box;
            box.Encapsulate(part.bounds);
            Box = any ? box : part.bounds;
            any = true;
        }

        return RuleLog.Decision("HiddenThing.Measure", any);
    }

    /// <summary>The answer of the search.</summary>
    internal void Set(bool hidden, float distance)
    {
        if (hidden && !IsHidden)
        {
            Hide(HiddenRules.KeepsShadow(distance));
        }
        else if (!hidden && IsHidden)
        {
            Show();
        }
        else
        {
            // it stays as it is
        }

        if (RuleLog.Due("HiddenThing.Set", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThing.Set", RuleLog.DetailSeconds, $"HiddenThing.Set: at {distance:0}m, " +
                                                                    $"hidden={IsHidden}");
        }
    }

    /// <summary>Its object is gone.</summary>
    internal void Leave()
    {
        if (IsThere)
        {
            Show();
        }

        _left.ForEach(one => HideBook.Lost(one.Part));
        if (RuleLog.Due("HiddenThing.Leave", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThing.Leave", RuleLog.DetailSeconds, $"HiddenThing.Leave: {_left.Count} part(s) " +
                                                                      $"were left out");
        }

        _left.Clear();
        _parts = null;
    }

    internal void Show()
    {
        foreach ((Renderer part, ShadowCastingMode mode) in _left.Where(one => one.Part != null))
        {
            HideBook.Set(part, HideBook.BehindWalls, false);
            part.shadowCastingMode = mode;
        }

        if (RuleLog.Due("HiddenThing.Show", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThing.Show", RuleLog.DetailSeconds, $"HiddenThing.Show: {_left.Count} part(s)");
        }

        _left.Clear();
        IsHidden = false;
    }

    // what the game or another mod switched off does not count
    private static bool IsDrawn(Renderer part)
    {
        return RuleLog.Decision("HiddenThing.IsDrawn",
            part.enabled && (!part.forceRenderingOff || HideBook.IsOurs(part)));
    }

    private void Hide(bool shadow)
    {
        foreach (Renderer part in _parts.Where(part => part != null && part.enabled))
        {
            _left.Add((part, part.shadowCastingMode));
            if (shadow && part.shadowCastingMode != ShadowCastingMode.Off)
            {
                part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
            else
            {
                HideBook.Set(part, HideBook.BehindWalls, true);
            }
        }

        IsHidden = true;
        if (RuleLog.Due("HiddenThing.Hide", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThing.Hide", RuleLog.DetailSeconds, $"HiddenThing.Hide: {_piece.name}, " +
                                                                     $"{_left.Count} part(s), shadow={shadow}");
        }
    }
}
