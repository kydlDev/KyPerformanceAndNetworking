// SlowBurn.cs - When must the fuel of a burning fire be stored? (NET-07)

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     When must the fuel of a burning fire be stored (NET-07)? The game does it every two seconds for every fire, and
///     each time all players near it are told. The time of the last store is in the record too, so nothing is lost by
///     waiting: the next store makes up for all of it.
/// </summary>
internal sealed class SlowBurn
{
    internal const double StoreSeconds = 30d;

    // the time between two looks of the game, so that a fire never burns longer than its fuel
    private const double LookSeconds = 2d;
    private bool _burned;
    private bool _known;

    /// <summary>When the fire was looked at last, in the game's ticks.</summary>
    internal long LookedAt { get; private set; }

    /// <summary>Did it burn before this look?</summary>
    internal bool Before { get; private set; }

    /// <summary>When the look before was.</summary>
    internal long BeforeAt { get; private set; }

    /// <summary>
    ///     A new look. Expected outcome: Wait while it burns on or stays out; Settle when it just went out or started,
    ///     so that the time before is counted as it really was; Store in all other cases.
    /// </summary>
    internal SlowBurnStep Look(long now, bool burns, double stored, double fuel, double secondsPerFuel)
    {
        bool changed = _known && burns != _burned;
        bool last = burns && fuel * secondsPerFuel <= stored + LookSeconds;
        SlowBurnStep step = SlowBurnStep.Wait;
        if (changed)
        {
            step = SlowBurnStep.Settle;
        }
        else if (!_known || last || stored >= StoreSeconds)
        {
            step = SlowBurnStep.Store;
        }
        else
        {
            // the others know enough
        }

        Before = _burned;
        BeforeAt = LookedAt;
        _known = true;
        _burned = burns;
        LookedAt = now;
        if (RuleLog.Due("SlowBurn.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SlowBurn.Look", RuleLog.DetailSeconds,
                $"SlowBurn.Look: burns={burns}, stored {stored:0}s ago, fuel={fuel:0.00}, returns {step}");
        }

        return step;
    }
}
