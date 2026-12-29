// WorkCounter.cs - How often a feature did work and how often it could leave work out (FND-08).

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     How often a feature did work and how often it could leave work out (FND-08). Plain numbers, so it may stay on.
/// </summary>
internal sealed class WorkCounter
{
    private readonly Dictionary<string, int> _reasons = new();

    internal long Done { get; private set; }

    internal long Skipped { get; private set; }

    /// <summary>The same two numbers since the start of the game; the report does not set them back.</summary>
    internal (long Done, long Skipped) Ever { get; private set; }

    /// <summary>Nothing happened since the numbers began at zero: the report leaves it out.</summary>
    internal bool IsIdle => Done + Skipped == 0L;

    /// <summary>Counts one call that did its work, or that could be left out.</summary>
    internal void Count(bool worked)
    {
        Done += worked ? 1 : 0;
        Skipped += worked ? 0 : 1;
        Ever = (Ever.Done + (worked ? 1 : 0), Ever.Skipped + (worked ? 0 : 1));
        if (RuleLog.Due("WorkCounter.Count", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorkCounter.Count", RuleLog.DetailSeconds,
                $"WorkCounter.Count: worked={worked}, done={Done}, skipped={Skipped}");
        }
    }

    /// <summary>Notes what asked for expensive work, in a few words (FND-13).</summary>
    internal void Because(string reason)
    {
        _reasons.TryGetValue(reason, out int times);
        _reasons[reason] = times + 1;
        if (RuleLog.Due("WorkCounter.Because", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorkCounter.Because", RuleLog.DetailSeconds, $"WorkCounter.Because: {reason}, {times + 1}");
        }
    }

    /// <summary>
    ///     What asked most often since the last call, for example "a piece changed 12"; empty without any.
    /// </summary>
    internal string TakeReasons()
    {
        string text = string.Join(", ",
            _reasons.OrderByDescending(one => one.Value).Select(one => $"{one.Key} {one.Value}"));
        _reasons.Clear();
        RuleLog.Verbose($"WorkCounter.TakeReasons: {text}");
        return text;
    }

    /// <summary>
    ///     The features whose work was asked for again most often without any change, the worst first (FND-13).
    /// </summary>
    internal static string WorstRepeats(IEnumerable<(string Id, WorkCounter Counter)> all)
    {
        string worst = string.Join(", ", all.Where(one => one.Counter.Skipped > 0)
            .OrderByDescending(one => one.Counter.Skipped).Take(5)
            .Select(one => $"{one.Id} {one.Counter.Skipped} of {one.Counter.Skipped + one.Counter.Done}"));
        RuleLog.Verbose($"WorkCounter.WorstRepeats: {worst}");
        return worst;
    }

    /// <summary>The numbers since the last call; they start again at zero.</summary>
    internal string TakeText()
    {
        string text = $"{Done} done, {Skipped} skipped";
        Done = 0;
        Skipped = 0;
        RuleLog.Verbose($"WorkCounter.TakeText: {text}");
        return text;
    }
}
