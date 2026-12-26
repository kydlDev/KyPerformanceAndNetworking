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
    private const float ListSeconds = 4f;
    private const int PerFrame = 300;
    private const double RoundSeconds = 2d;
    private const double TidySeconds = 4d;

    private readonly Dictionary<ZNetView, List<FarPart>> _known = new();
    private readonly float _limit;
    private readonly string _name;
    private readonly float _nearest;
    private readonly List<ZNetView> _order = new();
    private readonly TurnPace _pace = new(RoundSeconds, PerFrame);
    private readonly Func<ZNetView, IEnumerable<FarPart>> _partsOf;
    private readonly TurnPace _tidying = new(TidySeconds, PerFrame);
    private ZNetView[] _all = Array.Empty<ZNetView>();
    private int _count;
    private int _next;
    private float _nextList;
    private int _nextTidy;

    /// <param name="name">For the log.</param>
    /// <param name="limit">Smaller parts of the picture are left out.</param>
    /// <param name="nearest">Objects that were never farther away than this are not looked at.</param>
    /// <param name="partsOf">What of an object may be left out.</param>
    internal FarWalk(string name, float limit, float nearest, Func<ZNetView, IEnumerable<FarPart>> partsOf)
    {
        _name = name;
        _limit = limit;
        _nearest = nearest;
        _partsOf = partsOf;
        ModLog.Verbose($"FarWalk: {name}, limit {limit}");
    }

    internal int Gone { get; private set; }

    internal void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null)
        {
            if (now >= _nextList)
            {
                _nextList = now + ListSeconds;
                _count = SceneThings.Copy(ref _all);
            }

            Tidy();
            float tangent = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            int turns = _pace.Turns(_count, Time.unscaledDeltaTime);
            for (int i = 0; i < turns; i++)
            {
                _next = _next + 1 < _count ? _next + 1 : 0;
                Look(_all[_next], camera.transform.position, tangent);
            }
        }

        if (RuleLog.Due("FarWalk.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Round", RuleLog.DetailSeconds, $"FarWalk.Round: {_name}, {_count} object(s), " +
                                                                  $"{Gone} part(s) left out");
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
        _order.Clear();
        _all = Array.Empty<ZNetView>();
        _count = 0;
        _next = 0;
        _nextList = 0f;
        _nextTidy = 0;
        Gone = 0;
    }

    // objects that are gone are forgotten, some in each frame too
    private void Tidy()
    {
        int turns = _tidying.Turns(_order.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _nextTidy = _nextTidy + 1 < _order.Count ? _nextTidy + 1 : 0;
            ZNetView thing = _order[_nextTidy];
            if (thing == null)
            {
                Gone -= _known[thing].Count(part => part.IsGone);
                _known.Remove(thing);
                _order[_nextTidy] = _order[_order.Count - 1];
                _order.RemoveAt(_order.Count - 1);
            }
        }

        if (RuleLog.Due("FarWalk.Tidy", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Tidy", RuleLog.DetailSeconds, $"FarWalk.Tidy: {_name}, {_known.Count} known");
        }
    }

    private void Look(ZNetView thing, Vector3 eye, float tangent)
    {
        bool here = thing != null;
        float distance = here ? Vector3.Distance(thing.transform.position, eye) : 0f;
        List<FarPart> parts = null;

        // what was never far away needs no list of its parts
        if (here && !_known.TryGetValue(thing, out parts) && distance > _nearest)
        {
            parts = _partsOf(thing).ToList();

            // a place whose ruins are still loading is asked again
            if (parts.Count > 0 || !thing.TryGetComponent(out LocationProxy _))
            {
                _known[thing] = parts;
                _order.Add(thing);
            }
        }

        for (int i = 0; parts != null && i < parts.Count; i++)
        {
            FarPart part = parts[i];
            bool goes = part.IsThere && part.MayGo(eye, tangent, _limit);
            if (goes != part.IsGone)
            {
                Gone += goes ? 1 : -1;
                part.Show(!goes);
            }

            part.StandStill(true);
        }

        if (RuleLog.Due("FarWalk.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Look", RuleLog.DetailSeconds, $"FarWalk.Look: {_name}, here={here}, at " +
                                                                 $"{distance:0}m, {parts?.Count} part(s)");
        }
    }
}
