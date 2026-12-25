// FarWalk.cs - Goes round all objects, some in each frame, and leaves out parts too small in the picture (BIO-02,
// BIO-03).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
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

    private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> All =
        AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");

    private readonly Dictionary<ZNetView, List<FarPart>> _known = new();
    private readonly float _limit;
    private readonly float _nearest;
    private readonly string _name;
    private readonly Func<ZNetView, IEnumerable<FarPart>> _partsOf;
    private readonly TurnPace _pace = new(RoundSeconds, PerFrame);
    private readonly List<ZNetView> _things = new();
    private int _next;
    private float _nextList;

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
            List(now);
            float tangent = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            int turns = _pace.Turns(_things.Count, Time.unscaledDeltaTime);
            for (int i = 0; i < turns; i++)
            {
                _next = _next + 1 < _things.Count ? _next + 1 : 0;
                Look(_things[_next], camera.transform.position, tangent);
            }
        }

        if (RuleLog.Due("FarWalk.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.Round", RuleLog.DetailSeconds, $"FarWalk.Round: {_name}, {_things.Count} " +
                                                                  $"object(s), {Gone} part(s) left out");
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
        _nextList = 0f;
        Gone = 0;
    }

    private void List(float now)
    {
        if (now >= _nextList)
        {
            _nextList = now + ListSeconds;
            _things.Clear();
            _things.AddRange(All(ZNetScene.instance).Values);
            foreach (ZNetView gone in _known.Keys.Where(thing => thing == null).ToList())
            {
                Gone -= _known[gone].Count(part => part.IsGone);
                _known.Remove(gone);
            }
        }

        if (RuleLog.Due("FarWalk.List", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarWalk.List", RuleLog.DetailSeconds, $"FarWalk.List: {_name}, {_known.Count} known");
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
