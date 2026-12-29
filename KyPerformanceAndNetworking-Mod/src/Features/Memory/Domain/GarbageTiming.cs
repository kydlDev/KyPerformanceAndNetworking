// GarbageTiming.cs - When is garbage collected? Rarely, in small parts, and not while loading, with limits (SAV-12).

using System;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Memory.Domain;

/// <summary>
///     When is garbage collected (SAV-12)? While loading it waits up to a limit. It is done once as soon as the screen
///     is black: the game waits there for two seconds in any case, and in a very large base a collection takes half a
///     second, which came on top when it was done at the end (2026-12-27). In a fight it waits for a limited time and
///     amount, and is made up for in small parts afterwards. On a PC with enough free memory it waits in normal play
///     too, because the end of every collection stops the game for a moment: in a very large base for 60 to 100 ms
///     every ten seconds.
/// </summary>
internal sealed class GarbageTiming
{
    private const int Mega = Units.MegabyteBits;

    /// <summary>In a fight it waits so many seconds at most.</summary>
    internal const double FightSeconds = 20d;

    /// <summary>In a fight at most so much more memory is used.</summary>
    internal const long FightBytes = 64L << 20;

    /// <summary>The parts afterwards take so many seconds at most; then the game goes on as usual.</summary>
    internal const double PartSeconds = 10d;

    /// <summary>After the parts the next fight waits so long before it may hold back again.</summary>
    internal const double RestSeconds = 30d;

    /// <summary>So many seconds after the begin the screen is black, and the game still waits.</summary>
    internal const double BlackSeconds = 1.1d;

    /// <summary>With so much new garbage it is done once more before the screen goes away.</summary>
    internal const long ReadyBytes = 256L << 20;

    /// <summary>At a quiet moment so much is worth a collection.</summary>
    internal const long QuietBytes = 64L << 20;

    // after a finished collection the next one may be held back at once
    private const double Breath = 1d;

    private readonly long _loadingBytes;
    private readonly long _playBytes;
    private long _base;
    private bool _early;
    private Phase _phase;
    private double _restUntil = double.NegativeInfinity;
    private double _since;

    /// <param name="loadingBytes">So much more memory may be used while loading.</param>
    /// <param name="playBytes">And so much more in normal play; 0 leaves that to the game.</param>
    internal GarbageTiming(long loadingBytes, long playBytes = 0L)
    {
        _loadingBytes = loadingBytes;
        _playBytes = playBytes;
        RuleLog.Verbose($"GarbageTiming: up to {loadingBytes >> Mega} MB while loading, {playBytes >> Mega} in play");
    }

    /// <summary>
    ///     Is something left to do after a part? The engine begins the next collection at once when one is finished,
    ///     and each end stops the game: 22 of them in 15 seconds, up to 66 ms each (measured on 2026-12-26). One is
    ///     enough.
    /// </summary>
    /// <param name="engineHasMore">What the engine says.</param>
    /// <param name="before">Finished collections before the part.</param>
    /// <param name="after">Finished collections after it.</param>
    internal static bool HasMore(bool engineHasMore, int before, int after)
    {
        return RuleLog.Decision("GarbageTiming.HasMore", engineHasMore && after == before);
    }

    /// <param name="loading">Is a loading screen up?</param>
    /// <param name="ready">Is it about to go away?</param>
    /// <param name="fight">Is the player in a fight, and can this PC collect in parts?</param>
    /// <param name="used">Memory in use, in bytes.</param>
    /// <param name="moreParts">Was something left after the last part?</param>
    /// <param name="now">Seconds.</param>
    /// <param name="quiet">Would nobody notice a short stop, or is memory short?</param>
    internal GarbageStep Next(bool loading, bool ready, bool fight, long used, bool moreParts, double now,
        bool quiet = false)
    {
        GarbageStep step = loading ? WhileLoading(ready, used, now) : InPlay(fight, used, moreParts, now, quiet);
        if (RuleLog.Due("GarbageTiming.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GarbageTiming.Next", RuleLog.DetailSeconds, $"GarbageTiming.Next: loading={loading}, " +
                                                                       $"ready={ready}, fight={fight}, " +
                                                                       $"{used >> Mega} MB, {_phase}, returns {step}");
        }

        return step;
    }

    private GarbageStep WhileLoading(bool ready, long used, double now)
    {
        GarbageStep step;
        if (_phase == Phase.Loaded)
        {
            step = GarbageStep.Usual;
        }
        else if (_phase != Phase.Loading)
        {
            Enter(Phase.Loading, used, now);
            _early = true;
            step = GarbageStep.Hold;
        }
        else if (ready)
        {
            bool much = used - _base > ReadyBytes;
            Enter(Phase.Loaded, used, now);
            step = much ? GarbageStep.Full : GarbageStep.Usual;
        }
        else if (_early && now - _since >= BlackSeconds)
        {
            _early = false;
            step = GarbageStep.Full;
        }
        else
        {
            step = used - _base > _loadingBytes ? GarbageStep.Full : GarbageStep.Hold;
        }

        // after a full one the next frame tells how much is left
        _base = step == GarbageStep.Full ? long.MaxValue : Math.Min(_base, used);
        if (RuleLog.Due("GarbageTiming.WhileLoading", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GarbageTiming.WhileLoading", RuleLog.DetailSeconds, $"GarbageTiming.WhileLoading: " +
                                                                               $"{_phase}, returns {step}");
        }

        return step;
    }

    private double Pause(bool moreParts)
    {
        return RuleLog.Decision("GarbageTiming.Pause", _playBytes > 0L && !moreParts ? Breath : RestSeconds);
    }

    private bool Holds(bool fight, long used, double now, bool quiet)
    {
        long most = quiet ? QuietBytes : _playBytes;
        bool holds = used - _base < most;
        if (_phase == Phase.Fight)
        {
            holds = fight && now - _since < FightSeconds && used - _base < FightBytes;
        }

        return RuleLog.Decision("GarbageTiming.Holds", holds);
    }

    private GarbageStep InPlay(bool fight, long used, bool moreParts, double now, bool quiet)
    {
        GarbageStep step = GarbageStep.Usual;
        switch (_phase)
        {
            case Phase.Loading:
                Enter(Phase.Usual, used, now);
                step = GarbageStep.Full;
                break;
            case Phase.Fight or Phase.Play when Holds(fight, used, now, quiet):
                step = GarbageStep.Hold;
                break;
            case Phase.Fight:
            case Phase.Play:
                Enter(Phase.Parts, used, now);
                step = GarbageStep.Part;
                break;
            case Phase.Parts when moreParts && now - _since < PartSeconds:
                step = GarbageStep.Part;
                break;
            case Phase.Parts:
                Enter(Phase.Usual, used, now);
                _restUntil = now + Pause(moreParts);
                break;
            default:
                step = AfterRest(fight, used, now);
                break;
        }

        if (RuleLog.Due("GarbageTiming.InPlay", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GarbageTiming.InPlay", RuleLog.DetailSeconds, $"GarbageTiming.InPlay: {_phase}, returns " +
                                                                         $"{step}");
        }

        return step;
    }

    private GarbageStep AfterRest(bool fight, long used, double now)
    {
        GarbageStep step = GarbageStep.Usual;
        if (_playBytes > 0L && now >= _restUntil)
        {
            Enter(Phase.Play, used, now);
            step = GarbageStep.Hold;
        }
        else if (fight && now >= _restUntil)
        {
            Enter(Phase.Fight, used, now);
            step = GarbageStep.Hold;
        }
        else if (_phase == Phase.Loaded)
        {
            Enter(Phase.Usual, used, now);
        }
        else
        {
            // nothing to do
        }

        return RuleLog.Decision("GarbageTiming.AfterRest", step);
    }

    private void Enter(Phase phase, long used, double now)
    {
        RuleLog.Verbose($"GarbageTiming.Enter: {_phase} -> {phase} after {now - _since:0.0}s, {used >> Mega} MB");
        _phase = phase;
        _base = used;
        _since = now;
    }

    private enum Phase
    {
        Usual,
        Loading,
        Loaded,
        Fight,
        Play,
        Parts
    }
}
