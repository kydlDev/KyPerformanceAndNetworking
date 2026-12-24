// Retries.cs - How often may something that failed be tried again? (FIX-10)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Fixes.Domain;

/// <summary>How often may something that failed be tried again (FIX-10)?</summary>
internal sealed class Retries<TKey>
{
    private readonly Dictionary<TKey, int> _failed = new();
    private readonly int _most;

    internal Retries(int most)
    {
        _most = most;

        if (RuleLog.Due("Retries.Retries", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Retries.Retries", RuleLog.DetailSeconds, $"Retries.Retries: at most {most}");
        }
    }

    /// <summary>It failed once more. Expected outcome: true while another try is left.</summary>
    internal bool Again(TKey key)
    {
        _failed.TryGetValue(key, out int before);
        _failed[key] = before + 1;
        RuleLog.Verbose($"Retries.Again: {key} failed {before + 1} time(s) of {_most}");
        return before + 1 < _most;
    }

    internal void Clear()
    {
        if (RuleLog.Due("Retries.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Retries.Clear", RuleLog.DetailSeconds, $"Retries.Clear: {_failed.Count} noted");
        }

        _failed.Clear();
    }
}
