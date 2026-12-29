// Workers.cs - One place that gives work to other processor cores (FND-07).

using System;
using System.Collections.Generic;
using System.Threading;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Foundation.Execution;

/// <summary>
///     One place that gives work to other processor cores (FND-07). One core stays free for the game and one for the
///     graphics driver; a PC with four or fewer gets one piece of work at a time. What is given here only touches plain
///     numbers, never an object of the game.
/// </summary>
internal sealed class Workers
{
    private const int FewCores = 4;
    private const int Reserved = 2;
    private readonly int _most;
    private readonly Queue<Action> _waiting = new();
    private int _running;

    internal Workers(int cores)
    {
        _most = MostAtOnce(cores);
        RuleLog.Verbose($"Workers: {_most} at once of {cores} cores");
    }

    /// <summary>The one of the mod.</summary>
    internal static Workers All { get; } = new(Environment.ProcessorCount);

    internal static int MostAtOnce(int cores)
    {
        return RuleLog.Decision("Workers.MostAtOnce", cores <= FewCores ? 1 : cores - Reserved);
    }

    /// <summary>
    ///     Runs it on another core, or as soon as one is free. An error in it is told and does not stop the next one.
    /// </summary>
    internal void Run(Action work)
    {
        bool starts;
        lock (_waiting)
        {
            starts = _running < _most;
            _running += starts ? 1 : 0;
            if (!starts)
            {
                _waiting.Enqueue(work);
            }
        }

        if (starts)
        {
            ThreadPool.QueueUserWorkItem(_ => Loop(work));
        }

        if (RuleLog.Take("Workers.Run", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"Workers.Run: starts={starts}");
        }
    }

    private void Loop(Action work)
    {
        int done = 0;
        while (work != null)
        {
            done++;
            try
            {
                work();
            }
            catch (Exception ex)
            {
                ThreadNotes.Warn($"Workers.Loop: {ex.GetType().FullName}: {ex.Message}");
            }

            lock (_waiting)
            {
                work = _waiting.Count > 0 ? _waiting.Dequeue() : null;
                _running -= work == null ? 1 : 0;
            }
        }

        if (RuleLog.Take("Workers.Loop", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"Workers.Loop: {done} piece(s) of work, nothing more to do");
        }
    }
}
