// WorkCounter.cs - How often a feature did work and how often it could leave work out (FND-08).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     How often a feature did work and how often it could leave work out (FND-08). Plain numbers, so it may stay on.
/// </summary>
internal sealed class WorkCounter
{
    internal long Done { get; private set; }

    internal long Skipped { get; private set; }

    /// <summary>Counts one call that did its work, or that could be left out.</summary>
    internal void Count(bool worked)
    {
        Done += worked ? 1 : 0;
        Skipped += worked ? 0 : 1;
        if (RuleLog.Due("WorkCounter.Count", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WorkCounter.Count", RuleLog.DetailSeconds,
                $"WorkCounter.Count: worked={worked}, done={Done}, skipped={Skipped}");
        }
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
