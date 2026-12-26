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
    // so many looks later it is asked again what it is made of: a fire was lit, a thing was put on a stand
    private const int LooksUntilNew = 32;

    private readonly List<(Renderer Part, ShadowCastingMode Mode)> _left = new();
    private readonly Piece _piece;
    private bool _any;
    private int _misses;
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

    /// <summary>The number of its next look.</summary>
    internal int Look { get; private set; }

    /// <summary>What it is made of now. Expected outcome: false when nothing of it is drawn.</summary>
    internal bool Measure()
    {
        if (_parts == null || Look % LooksUntilNew == 0)
        {
            _parts = _piece.GetComponentsInChildren<Renderer>(false);
            _any = false;
            foreach (Renderer part in _parts.Where(IsDrawn))
            {
                Bounds box = Box;
                box.Encapsulate(part.bounds);
                Box = _any ? box : part.bounds;
                _any = true;
            }
        }

        return RuleLog.Decision("HiddenThing.Measure", _any);
    }

    /// <summary>The answer of one look.</summary>
    internal void Answer(bool seen, float distance)
    {
        Look++;
        _misses = HiddenRules.Next(_misses, seen);
        bool hidden = HiddenRules.IsHidden(_misses);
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

        if (RuleLog.Due("HiddenThing.Answer", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThing.Answer", RuleLog.DetailSeconds, $"HiddenThing.Answer: seen={seen}, at " +
                                                                       $"{distance:0}m, hidden={IsHidden}");
        }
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
        _misses = 0;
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
