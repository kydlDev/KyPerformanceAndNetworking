// ThreadNotes.cs - Log lines of other threads, written by the main thread.

using System.Collections.Concurrent;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Log lines of other threads, written by the main thread: a log line from another thread can stop the game. It
///     keeps the first lines when nobody writes them for a while, because those show how a fault began.
/// </summary>
internal static class ThreadNotes
{
    /// <summary>More lines than this do not wait.</summary>
    internal const int Most = 200;

    private static readonly ConcurrentQueue<(bool Warns, string Line)> Waiting = new();

    /// <summary>A line for the debug log. Callers ask <see cref="RuleLog.Take" /> before they build the text.</summary>
    internal static void Verbose(string line)
    {
        if (RuleLog.IsOn())
        {
            Keep(false, line);
        }
    }

    /// <summary>A line that is always written.</summary>
    internal static void Warn(string line)
    {
        Keep(true, line);
    }

    /// <summary>On the main thread. Expected outcome: true while a line waits.</summary>
    internal static bool TryTake(out (bool Warns, string Line) note)
    {
        return Waiting.TryDequeue(out note);
    }

    private static void Keep(bool warns, string line)
    {
        if (Waiting.Count < Most)
        {
            Waiting.Enqueue((warns, line));
        }
    }
}
