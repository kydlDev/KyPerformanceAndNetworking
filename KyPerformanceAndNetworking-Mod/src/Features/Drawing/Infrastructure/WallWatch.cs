// WallWatch.cs - A thread of its own looks which things are behind walls (REN-05).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     A thread of its own looks which things are behind walls (REN-05). The main thread never waits for it: it starts
///     a round, and some frames later it takes what is new. Between two rounds, and only then, it may change the walls
///     and the things.
/// </summary>
internal sealed class WallWatch
{
    private readonly AutoResetEvent _begins = new(false);
    private readonly List<(int Thing, bool Hidden, float Metres)> _news = new();
    private volatile bool _busy;
    private volatile bool _ends;
    private Spot _eye;
    private Spot _soon;
    private WatchedThing[] _things = new WatchedThing[1024];

    internal WallWatch()
    {
        var thread = new Thread(Work);
        thread.Name = "KyPAN walls";
        thread.IsBackground = true;
        thread.Priority = ThreadPriority.BelowNormal;
        thread.Start();
        ModLog.Verbose($"WallWatch: thread {thread.ManagedThreadId}");
    }

    /// <summary>May the walls and things be changed, and is the news complete?</summary>
    internal bool IsIdle => !_busy;

    /// <summary>It stopped after a fault.</summary>
    internal bool HasFailed { get; private set; }

    internal WallMap Walls { get; } = new();

    /// <summary>How many things there are.</summary>
    internal int Count { get; private set; }

    /// <summary>How long the last round took.</summary>
    internal double TookSeconds { get; private set; }

    /// <summary>What is hidden or seen since the last round. Only while it is idle.</summary>
    internal IReadOnlyList<(int Thing, bool Hidden, float Metres)> News => _news;

    /// <summary>Expected outcome: the number of the new thing.</summary>
    internal int Add(ThingBox box)
    {
        if (Count >= _things.Length)
        {
            Array.Resize(ref _things, _things.Length * Units.Twice);
        }

        _things[Count] = new WatchedThing { Box = box };
        return RuleLog.Decision("WallWatch.Add", Count++);
    }

    internal void Move(int thing, ThingBox box)
    {
        _things[thing].Box = box;
        if (RuleLog.Due("WallWatch.Move", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallWatch.Move", RuleLog.DetailSeconds, $"WallWatch.Move: thing {thing}");
        }
    }

    /// <summary>The thing is gone; the last one gets its number.</summary>
    internal void Remove(int thing)
    {
        Count--;
        _things[thing] = _things[Count];
        if (RuleLog.Due("WallWatch.Remove", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallWatch.Remove", RuleLog.DetailSeconds, $"WallWatch.Remove: {thing}, {Count} left");
        }
    }

    /// <summary>A round begins. Only while it is idle.</summary>
    internal void Begin(Spot eye, Spot soon)
    {
        _news.Clear();
        _eye = eye;
        _soon = soon;
        _busy = true;
        _begins.Set();
        if (RuleLog.Due("WallWatch.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WallWatch.Begin", RuleLog.DetailSeconds, $"WallWatch.Begin: {Count} thing(s), " +
                                                                    $"{Walls.Pieces} wall(s), the last round took " +
                                                                    $"{TookSeconds * Units.MsPerSecond:0.0}ms");
        }
    }

    /// <summary>The thread ends; what it still finds is for nobody.</summary>
    internal void End()
    {
        ModLog.Verbose($"WallWatch.End: {Count} thing(s), busy={_busy}");
        _ends = true;
        _begins.Set();
    }

    // on its own thread
    private void Work()
    {
        var clock = new Stopwatch();
        int rounds = 0;
        while (!_ends)
        {
            _begins.WaitOne();
            if (_busy && !_ends)
            {
                clock.Restart();
                LookAtAll();
                TookSeconds = clock.Elapsed.TotalSeconds;
                rounds++;
                _busy = false;
            }
        }

        ThreadNotes.Verbose($"WallWatch.Work: ends after {rounds} round(s)");
    }

    private void LookAtAll()
    {
        try
        {
            for (int i = 0; i < Count && !_ends; i++)
            {
                if (_things[i].HasChanged(Walls, _eye, _soon))
                {
                    _news.Add((i, _things[i].Hidden, _things[i].Box.Distance(_eye)));
                }
            }

            // what can be seen now comes first, because it is missing in the picture
            _news.Sort((one, other) => one.Hidden.CompareTo(other.Hidden));
        }
        catch (Exception ex)
        {
            HasFailed = true;
            _ends = true;
            ThreadNotes.Warn($"WallWatch.LookAtAll: {ex.GetType().FullName}: {ex.Message}. Things behind walls are " +
                             $"drawn from now on.");
        }

        if (RuleLog.Take("WallWatch.LookAtAll", RuleLog.DetailSeconds))
        {
            ThreadNotes.Verbose($"WallWatch.LookAtAll: {Count} thing(s), {_news.Count} new(s)");
        }
    }
}
