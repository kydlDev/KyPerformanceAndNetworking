// LastLines.cs - Keeps the last lines of the report (FND-08).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>Keeps the last lines of the report (FND-08).</summary>
internal sealed class LastLines
{
    /// <summary>A line a minute, so half an hour.</summary>
    internal const int Most = 30;

    private readonly Queue<string> _lines = new();

    internal IReadOnlyCollection<string> All => _lines;

    internal void Add(string line)
    {
        _lines.Enqueue(line);
        while (_lines.Count > Most)
        {
            _lines.Dequeue();
        }

        RuleLog.Verbose($"LastLines.Add: {_lines.Count} line(s)");
    }
}
