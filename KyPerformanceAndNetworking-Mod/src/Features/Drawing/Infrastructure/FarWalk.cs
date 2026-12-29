// FarWalk.cs - Goes round all objects, some in each frame, and leaves out parts too small in the picture (BIO-02,
// BIO-03).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Goes round all objects, some in each frame, and leaves out parts that are too small in the picture (BIO-02,
///     BIO-03). The ruins and ground of a place belong to one object, but each of their parts counts by itself. With
///     the largest view distance most of what the engine draws one by one is of that kind.
/// </summary>
internal sealed class FarWalk
{
    private const int PerFrame = 100;
    private const double RoundSeconds = 2d;

    // while the player stands, nothing gets larger or smaller in the picture
    private const float StandsWithin = 3f;
    private const float WhileStanding = 0.25f;

    private readonly Dictionary<ZNetView, List<FarPart>> _known = new();
    private readonly float _limit;
    private readonly string _name;
    private readonly float _nearest;
    private readonly TurnPace _pace = new(RoundSeconds, PerFrame);
    private readonly Func<ZNetView, IEnumerable<FarPart>> _partsOf;
    private readonly KindWalk _search;
    private readonly List<ZNetView> _things = new();
    private int _next;
    private Vector3 _seenFrom;
    private bool _stands;

    /// <param name="name">For the log.</param>
    /// <param name="limit">Smaller parts of the picture are left out.</param>
    /// <param name="nearest">Objects that were never farther away than this are not looked at.</param>
    /// <param name="wanted">Has an object of this kind parts that may ever be left out?</param>
    /// <param name="partsOf">What of an object may be left out.</param>
    internal FarWalk(string name, float limit, float nearest, Func<ZNetView, bool> wanted,
        Func<ZNetView, IEnumerable<FarPart>> partsOf)
    {
        _name = name;
        _limit = limit;
        _nearest = nearest;
        _partsOf = partsOf;
        _search = new KindWalk(name, wanted, _things.Add);
        ModLog.Verbose($"FarWalk: {name}, limit {limit}");
    }

    internal int Gone { get; private set; }

    internal void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            _search.Round(now);
            float tangent = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 eye = camera.transform.position;
            _stands = _stands && Vector3.Distance(eye, _seenFrom) < StandsWithin;
            int turns = _pace.Turns(_things.Count, Time.unscaledDeltaTime * (_stands ? WhileStanding : 1f));
            for (int i = 0; i < turns; i++)
            {
                TakeNext(eye, tangent);
            }
        }

        if (RuleLog.Due("FarWalk.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Round", RuleLog.DetailSeconds, $"FarWalk.Round: {_name}, {_things.Count} " +
                                                                  $"object(s), {Gone} part(s) left out");
        }
    }

    private void TakeNext(Vector3 eye, float tangent)
    {
        _next = _next + 1 < _things.Count ? _next + 1 : 0;
        if (_next == 0)
        {
            // one whole round without a step: all were looked at from here
            _stands = Vector3.Distance(eye, _seenFrom) < StandsWithin;
            _seenFrom = eye;
        }

        if (_next < _things.Count && _things[_next] == null)
        {
            // the last one has its place now and is looked at next: after leaving a base of 100,000 pieces half of them
            // stayed in memory for each round (SAV-16)
            Drop(_next);
            _next--;
            _stands = false;
        }
        else if (_next < _things.Count)
        {
            Look(_things[_next], eye, tangent);
        }
        else
        {
            // the last ones are gone
        }

        if (RuleLog.Due("FarWalk.TakeNext", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.TakeNext", RuleLog.DetailSeconds, $"FarWalk.TakeNext: {_next} of {_things.Count}");
        }
    }

    /// <summary>Everything is drawn again.</summary>
    internal void Forget()
    {
        ModLog.Verbose($"FarWalk.Forget: {_name}, {Gone} part(s) come back");
        foreach (FarPart part in _known.Values.SelectMany(parts => parts))
        {
            part.Show(true);
            part.StandStill(false);
        }

        _known.Clear();
        _things.Clear();
        _search.Forget();
        _next = 0;
        _stands = false;
        _seenFrom = Vector3.zero;
        Gone = 0;
    }

    /// <summary>What it knows and leaves out now; for the tests.</summary>
    internal string Text()
    {
        string text = $"{_name}: {_things.Count} object(s), {_known.Count} looked at, " +
                      $"{_known.Values.Sum(parts => parts.Count)} part(s), {Gone} left out, stands={_stands}";
        ModLog.Verbose($"FarWalk.Text: returns {text}");
        return text;
    }

    // an object that is gone gives its place to the last one
    private void Drop(int place)
    {
        ZNetView thing = _things[place];
        bool known = _known.TryGetValue(thing, out List<FarPart> parts);
        if (known)
        {
            Gone -= parts.Count(part => part.IsGone);
            parts.ForEach(part => part.Leave());
            _known.Remove(thing);
        }

        _things[place] = _things[_things.Count - 1];
        _things.RemoveAt(_things.Count - 1);
        if (RuleLog.Due("FarWalk.Drop", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Drop", RuleLog.DetailSeconds, $"FarWalk.Drop: {_name}, known={known}, " +
                                                                 $"{_things.Count} left");
        }
    }

    private void Look(FarPart part, Vector3 eye, float tangent)
    {
        bool goes = part.IsThere && part.MayGo(eye, tangent, _limit);
        if (goes != part.IsGone)
        {
            Gone += goes ? 1 : -1;
            part.Show(!goes);
        }

        part.StandStill(true);
        if (RuleLog.Due("FarWalk.Look.Part", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Look.Part", RuleLog.DetailSeconds, $"FarWalk.Look: {_name}, one part, goes={goes}");
        }
    }

    private List<FarPart> List(ZNetView thing)
    {
        var parts = _partsOf(thing).ToList();

        // a place whose ruins are still loading is asked again
        if (parts.Count > 0 || !thing.TryGetComponent(out LocationProxy _))
        {
            _known[thing] = parts;
        }

        return RuleLog.Decision("FarWalk.List", parts);
    }

    private void Look(ZNetView thing, Vector3 eye, float tangent)
    {
        bool here = thing != null;
        float distance = here ? Vector3.Distance(thing.transform.position, eye) : 0f;
        List<FarPart> parts = null;

        // what was never far away needs no list of its parts
        if (here && !_known.TryGetValue(thing, out parts) && distance > _nearest)
        {
            parts = List(thing);
        }

        for (int i = 0; parts != null && i < parts.Count; i++)
        {
            Look(parts[i], eye, tangent);
        }

        if (RuleLog.Due("FarWalk.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Look", RuleLog.DetailSeconds, $"FarWalk.Look: {_name}, here={here}, at " +
                                                                 $"{distance:0}m, {parts?.Count} part(s)");
        }
    }
}
