// LineQueue.cs - Lines of the log that wait for the disk (FND-14). It works below the log, so it never writes a line.

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.LogLines.Domain;

/// <summary>Lines of the log that wait for the disk, in their order (FND-14). Any thread may add and take.</summary>
internal sealed class LineQueue
{
    private readonly object _gate = new();
    private List<string> _lines = new();

    internal void Add(string line)
    {
        lock (_gate)
        {
            _lines.Add(line);
        }
    }

    /// <summary>All that wait; nothing waits any more then.</summary>
    internal List<string> Take()
    {
        lock (_gate)
        {
            List<string> all = _lines;
            _lines = new List<string>();
            return all;
        }
    }
}
