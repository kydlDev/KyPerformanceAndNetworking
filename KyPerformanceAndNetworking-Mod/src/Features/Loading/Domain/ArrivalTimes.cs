// ArrivalTimes.cs - What a loading screen waited for (STR-17).

using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>What a loading screen waited for (STR-17): after how many seconds each part was there.</summary>
internal sealed class ArrivalTimes
{
    private readonly List<(string What, double Seconds)> _reached = new();
    private double _began;
    private double _createdMs;
    private int _runs;

    /// <summary>So many objects were made behind this screen.</summary>
    internal int Objects { get; private set; }

    internal void Begin(double now)
    {
        RuleLog.Verbose($"ArrivalTimes.Begin: {_reached.Count} part(s) before");
        _reached.Clear();
        _began = now;
        Objects = 0;
        _createdMs = 0d;
        _runs = 0;
    }

    /// <summary>This part is there now. Only the first time counts.</summary>
    internal void Reached(string what, double now)
    {
        bool first = !_reached.Exists(one => one.What == what);
        if (first)
        {
            _reached.Add((what, now - _began));
        }

        if (RuleLog.Due("ArrivalTimes.Reached", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalTimes.Reached", RuleLog.DetailSeconds, $"ArrivalTimes.Reached: {what}, " +
                                                                         $"first={first}");
        }
    }

    /// <summary>So many objects were made in one run, and it took so long.</summary>
    internal void Created(int count, double ms)
    {
        Objects += count;
        _createdMs += ms;
        _runs++;
        if (RuleLog.Due("ArrivalTimes.Created", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ArrivalTimes.Created", RuleLog.DetailSeconds, $"ArrivalTimes.Created: {Objects} so far");
        }
    }

    /// <summary>Expected outcome: one line for the log.</summary>
    internal string Text(double now)
    {
        string parts = string.Join(", ", _reached.Select(one => $"{one.What} {Number(one.Seconds)}"));
        string result = $"{Number(now - _began)} s ({parts}); {Objects} objects in {_runs} runs took " +
                        $"{Number(_createdMs / 1000d)} s";
        return RuleLog.Decision("ArrivalTimes.Text", result);
    }

    private static string Number(double seconds)
    {
        return RuleLog.Decision("ArrivalTimes.Number", seconds.ToString("0.0", CultureInfo.InvariantCulture));
    }
}
