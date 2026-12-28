// KindWalk.cs - Finds the objects of some kinds among all objects, some in each frame (REN-07, 08, 14).

using System;
using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Finds the objects of some kinds among all objects, some in each frame (REN-07, 08, 14). To ask all of them in
///     one frame took 30 ms in a base of 117,600 objects, and three features did that every four seconds. The first
///     object of a kind answers for all of them.
/// </summary>
internal sealed class KindWalk
{
    private const int PerFrame = 1500;
    private const double RoundSeconds = 1d;
    private const float RestSeconds = 3f;

    // walks that began together do not stay together
    private const float Apart = 0.25f;

    private static int _walks;
    private readonly HashSet<ZNetView> _found = new();
    private readonly Action<ZNetView> _isNew;
    private readonly Dictionary<int, bool> _kinds = new();
    private readonly string _name;
    private readonly TurnPace _pace = new(RoundSeconds, PerFrame);
    private readonly float _rest;
    private readonly Func<ZNetView, bool> _wanted;
    private ZNetView[] _all = Array.Empty<ZNetView>();
    private float _begins;
    private int _count;
    private int _next;

    /// <param name="name">For the log.</param>
    /// <param name="wanted">Is it an object of such a kind? Asked once for each kind.</param>
    /// <param name="isNew">Called once for each object that was found.</param>
    internal KindWalk(string name, Func<ZNetView, bool> wanted, Action<ZNetView> isNew)
    {
        _name = name;
        _wanted = wanted;
        _isNew = isNew;
        _rest = NextRest();
        ModLog.Verbose($"KindWalk: {name}, rests {_rest:0.00}s after a round");
    }

    // the walks do not all begin in the same frame
    private static float NextRest()
    {
        float rest = RestSeconds + Apart * _walks;
        _walks++;
        ModLog.Verbose($"KindWalk.NextRest: walk {_walks}, returns {rest:0.00}");
        return rest;
    }

    internal void Round(float now)
    {
        if (_next >= _count && now >= _begins)
        {
            _begins = now + _rest;
            _found.RemoveWhere(thing => thing == null);
            _count = SceneThings.Copy(ref _all);
            _next = 0;
        }

        int until = _next < _count ? Math.Min(_count, _next + _pace.Turns(_count, Time.unscaledDeltaTime)) : _next;
        for (; _next < until; _next++)
        {
            Ask(_all[_next]);
        }

        if (RuleLog.Due("KindWalk.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindWalk.Round", RuleLog.DetailSeconds, $"KindWalk.Round: {_name}, {_next} of {_count}, " +
                                                                   $"{_found.Count} found");
        }
    }

    /// <summary>Everything is new again.</summary>
    internal void Forget()
    {
        ModLog.Verbose($"KindWalk.Forget: {_name}, {_found.Count} found");
        _found.Clear();
        _kinds.Clear();
        _all = Array.Empty<ZNetView>();
        _begins = 0f;
        _count = 0;
        _next = 0;
    }

    private void Ask(ZNetView thing)
    {
        ZDO record = thing != null ? thing.GetZDO() : null;
        bool wanted = false;
        if (record != null && !_kinds.TryGetValue(record.GetPrefab(), out wanted))
        {
            _kinds[record.GetPrefab()] = wanted = _wanted(thing);
        }

        if (wanted && _found.Add(thing))
        {
            _isNew(thing);
        }

        if (RuleLog.Due("KindWalk.Ask", RuleLog.DetailSeconds))
        {
            RuleLog.Every("KindWalk.Ask", RuleLog.DetailSeconds, $"KindWalk.Ask: {_name}, wanted={wanted}");
        }
    }
}
