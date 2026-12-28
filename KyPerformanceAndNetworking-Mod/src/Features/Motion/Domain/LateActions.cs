// LateActions.cs - Blows, jumps and stops wait until the drawn figure is where they happened (MOT-07).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Motion.Domain;

/// <summary>
///     Blows, jumps and stops wait until the drawn figure is where they happened (MOT-07). Those of one figure keep
///     their order, also when its delay gets shorter in between.
/// </summary>
/// <typeparam name="T">What does the action.</typeparam>
internal sealed class LateActions<T>
{
    /// <summary>An action never waits longer.</summary>
    internal const double Longest = 0.5d;

    private readonly List<(double At, T Who, string Name)> _waiting = new();

    internal int Count => _waiting.Count;

    internal void Add(T who, string name, double now, double delay)
    {
        double at = now + Math.Max(0d, Math.Min(Longest, delay));
        foreach ((double before, T other, string _) in _waiting)
        {
            at = EqualityComparer<T>.Default.Equals(other, who) ? Math.Max(at, before) : at;
        }

        _waiting.Add((at, who, name));
        if (RuleLog.Due("LateActions.Add", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LateActions.Add", RuleLog.DetailSeconds, $"LateActions.Add: {name} in {at - now:0.000}s, " +
                                                                    $"{_waiting.Count} wait");
        }
    }

    /// <summary>Does everything whose time has come, in order.</summary>
    internal void Do(double now, Action<T, string> act)
    {
        int i = 0;
        while (i < _waiting.Count)
        {
            (double at, T who, string name) = _waiting[i];
            if (at <= now)
            {
                _waiting.RemoveAt(i);
                act(who, name);
            }
            else
            {
                i++;
            }
        }

        if (RuleLog.Due("LateActions.Do", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LateActions.Do", RuleLog.DetailSeconds, $"LateActions.Do: {_waiting.Count} wait");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"LateActions.Clear: {_waiting.Count} wait");
        _waiting.Clear();
    }
}
