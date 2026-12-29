// WriteQueue.cs - Files that wait to be written: each name once, and not more than a slow disk can take (FND-12).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>
///     Files that wait to be written: each name once, and not more than a slow disk can take (FND-12). The store locks
///     it, because one thread fills it and another one empties it.
/// </summary>
internal sealed class WriteQueue
{
    private readonly HashSet<string> _known = new();
    private readonly long _most;
    private readonly Queue<(string Key, byte[] Content)> _queue = new();

    /// <param name="most">Bytes that may wait.</param>
    internal WriteQueue(long most)
    {
        _most = most;
        RuleLog.Verbose($"WriteQueue: at most {most} bytes wait");
    }

    internal bool IsEmpty => _queue.Count == 0;

    /// <summary>Bytes that wait.</summary>
    internal long Waiting { get; private set; }

    /// <summary>Expected outcome: false for a name that was there before, and when too much waits already.</summary>
    internal bool Add(string key, byte[] content)
    {
        bool takes = Waiting + content.Length <= _most && _known.Add(key);
        if (takes)
        {
            Waiting += content.Length;
            _queue.Enqueue((key, content));
        }

        if (RuleLog.Take("WriteQueue.Add", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WriteQueue.Add: {key}, {content.Length} byte(s), returns {takes}");
        }

        return takes;
    }

    /// <summary>The one that waits longest. Expected outcome: no name when nothing waits.</summary>
    internal (string Key, byte[] Content) Next()
    {
        (string Key, byte[] Content) next = default;
        if (!IsEmpty)
        {
            next = _queue.Dequeue();
            Waiting -= next.Content.Length;
        }

        if (RuleLog.Take("WriteQueue.Next", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WriteQueue.Next: returns {next.Key ?? "nothing"}, {Waiting} byte(s) wait");
        }

        return next;
    }
}
