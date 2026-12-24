// MassTurns.cs - Which of very many actions in one moment happen now, and which wait a few frames? (EXT-02)

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.MassActions.Domain;

/// <summary>
///     Which of very many actions in one moment happen now, and which wait a few frames (EXT-02)? The first ones of a
///     frame always happen, and so does everything that fits into the frame's time. Actions on the same thing keep
///     their order.
/// </summary>
/// <typeparam name="TThing">What something is done to.</typeparam>
/// <typeparam name="TAction">What is done.</typeparam>
internal sealed class MassTurns<TThing, TAction>
{
    /// <summary>So many a frame happen at once whatever they cost: more than any swing of the game itself.</summary>
    internal const int AlwaysNow = 8;

    /// <summary>Time of a frame, in milliseconds, for all of them together.</summary>
    internal const double FrameMs = 4d;

    private readonly Dictionary<TThing, int> _perThing = new();

    private readonly Queue<(TThing Thing, TAction Action)> _waiting = new();
    private int _frame = -1;
    private int _now;
    private double _spent;

    internal int Count => _waiting.Count;

    /// <summary>Is this a moment with too much in it?</summary>
    internal bool IsMass => _waiting.Count > 0;

    /// <summary>Expected outcome: true when it may happen in this frame.</summary>
    internal bool MayNow(int frame, TThing thing)
    {
        NewFrame(frame);
        bool may = !_perThing.ContainsKey(thing) && (_now < AlwaysNow || _spent < FrameMs);
        _now += may ? 1 : 0;
        if (RuleLog.Due("MassTurns.MayNow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassTurns.MayNow", RuleLog.DetailSeconds, $"MassTurns.MayNow: {_now} now, {_spent:0.0}ms, " +
                                                                     $"{_waiting.Count} wait, returns {may}");
        }

        return may;
    }

    /// <summary>An action was done. Expected outcome: all time that such actions took in this frame.</summary>
    internal double Spent(int frame, double milliseconds)
    {
        NewFrame(frame);
        _spent += milliseconds;
        if (RuleLog.Due("MassTurns.Spent", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassTurns.Spent", RuleLog.DetailSeconds, $"MassTurns.Spent: {milliseconds:0.00}ms, " +
                                                                    $"together {_spent:0.0}ms");
        }

        return _spent;
    }

    internal void Wait(TThing thing, TAction action)
    {
        _waiting.Enqueue((thing, action));
        _perThing.TryGetValue(thing, out int before);
        _perThing[thing] = before + 1;
        if (RuleLog.Due("MassTurns.Wait", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassTurns.Wait", RuleLog.DetailSeconds, $"MassTurns.Wait: {_waiting.Count} wait, on " +
                                                                   $"{_perThing.Count} thing(s)");
        }
    }

    /// <summary>The next one that waits. Only call it when there is one.</summary>
    internal (TThing Thing, TAction Action) Next()
    {
        (TThing thing, TAction action) = _waiting.Dequeue();
        int left = _perThing[thing] - 1;
        if (left == 0)
        {
            _perThing.Remove(thing);
        }
        else
        {
            _perThing[thing] = left;
        }

        if (RuleLog.Due("MassTurns.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassTurns.Next", RuleLog.DetailSeconds, $"MassTurns.Next: returns the oldest one, " +
                                                                   $"{_waiting.Count} wait");
        }

        return (thing, action);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"MassTurns.Clear: {_waiting.Count} waited");
        _waiting.Clear();
        _perThing.Clear();
        _spent = 0d;
        _now = 0;
    }

    private void NewFrame(int frame)
    {
        if (frame != _frame)
        {
            _frame = frame;
            _now = 0;
            _spent = 0d;
        }

        if (RuleLog.Due("MassTurns.NewFrame", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MassTurns.NewFrame", RuleLog.DetailSeconds, $"MassTurns.NewFrame: frame {frame}");
        }
    }
}
