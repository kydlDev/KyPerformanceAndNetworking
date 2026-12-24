// OnlyOnce.cs - Remembers the numbers of the last messages, so that none counts twice (OWN-06).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>Remembers the numbers of the last messages, so that none counts twice (OWN-06).</summary>
internal sealed class OnlyOnce
{
    /// <summary>Seconds a number is remembered, longer than any message can wait.</summary>
    internal const double Seconds = 60d;

    private readonly Queue<(long Id, double At)> _order = new();
    private readonly HashSet<long> _seen = new();

    internal int Count => _seen.Count;

    /// <summary>Expected outcome: true for the first time only.</summary>
    internal bool IsNew(long id, double now)
    {
        while (_order.Count > 0 && now - _order.Peek().At > Seconds)
        {
            _seen.Remove(_order.Dequeue().Id);
        }

        bool isNew = _seen.Add(id);
        if (isNew)
        {
            _order.Enqueue((id, now));
        }

        if (RuleLog.Due("OnlyOnce.IsNew", RuleLog.DetailSeconds))
        {
            RuleLog.Every("OnlyOnce.IsNew", RuleLog.DetailSeconds, $"OnlyOnce.IsNew: {id}, returns {isNew}, " +
                                                                   $"remembers {Count}");
        }

        return isNew;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"OnlyOnce.Clear: forgets {Count}");
        _seen.Clear();
        _order.Clear();
    }
}
