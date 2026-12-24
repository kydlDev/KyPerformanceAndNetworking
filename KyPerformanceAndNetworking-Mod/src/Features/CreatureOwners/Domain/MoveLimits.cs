// MoveLimits.cs - How many creatures may change hands in one pass (OWN-03, OWN-09).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     How many creatures may change hands in one pass (OWN-03, OWN-09): few in all, and from one owner a quarter of
///     his at most. A struggling one keeps the last four.
/// </summary>
internal sealed class MoveLimits
{
    internal const int PerPass = 4;
    internal const int Kept = 4;
    private readonly Dictionary<long, int> _from = new();
    private int _all;

    internal bool Allows(long owner, int runs)
    {
        _from.TryGetValue(owner, out int before);
        bool allows = _all < PerPass && before < Math.Max(1, runs / 4) && (runs - before > Kept || runs <= Kept);
        if (RuleLog.Due("MoveLimits.Allows", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MoveLimits.Allows", RuleLog.DetailSeconds, $"MoveLimits.Allows: {_all} in all, {before} " +
                $"of {runs} from him, returns {allows}");
        }

        return allows;
    }

    internal void Count(long owner)
    {
        _from.TryGetValue(owner, out int before);
        _from[owner] = before + 1;
        _all++;
        RuleLog.Verbose($"MoveLimits.Count: {before + 1} from him, {_all} in all");
    }

    internal void NextPass()
    {
        _from.Clear();
        _all = 0;
        if (RuleLog.Due("MoveLimits.NextPass", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MoveLimits.NextPass", RuleLog.DetailSeconds, $"MoveLimits.NextPass: {_all} moved");
        }
    }
}
