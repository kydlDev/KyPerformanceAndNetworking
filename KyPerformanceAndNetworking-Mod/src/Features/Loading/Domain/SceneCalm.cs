// SceneCalm.cs - Must the game look at every object around the player again? (STR-01)

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     Must the game look at every object around the player again (STR-01)? It does so thirty times a second. When the
///     last look had nothing left to do, the next one can only find something after an object came, went or changed its
///     zone, or after the player did.
/// </summary>
internal sealed class SceneCalm
{
    /// <summary>A look without a reason, in seconds: it catches what nobody told about.</summary>
    internal const double SafetySeconds = 0.25d;

    private bool _done;
    private double _lookedAt = double.NegativeInfinity;
    private int _news;
    private int _newsAtLook = -1;
    private (int East, int North, int Distance) _place;

    /// <summary>Did the last look come only because of the time?</summary>
    internal bool WasSafetyLook { get; private set; }

    /// <summary>Something came, went or changed its zone near the player.</summary>
    internal void News()
    {
        _news++;

        if (RuleLog.Due("SceneCalm.News", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneCalm.News", RuleLog.DetailSeconds, $"SceneCalm.News: number {_news}");
        }
    }

    /// <summary>Expected outcome: true when the game must look now.</summary>
    internal bool MustLook((int East, int North, int Distance) place, bool loading, double now)
    {
        bool reason = loading || !_done || _news != _newsAtLook || place != _place;
        WasSafetyLook = !reason && now - _lookedAt >= SafetySeconds;
        bool look = reason || WasSafetyLook;
        if (look)
        {
            _place = place;
            _newsAtLook = _news;
            _lookedAt = now;
        }

        if (RuleLog.Due("SceneCalm.MustLook", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneCalm.MustLook", RuleLog.DetailSeconds, $"SceneCalm.MustLook: reason={reason}, " +
                                                                       $"safety={WasSafetyLook}, returns {look}");
        }

        return look;
    }

    /// <summary>The look is over. <paramref name="done" />: every object is there and none must go.</summary>
    internal void Looked(bool done)
    {
        _done = done;

        if (RuleLog.Due("SceneCalm.Looked", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneCalm.Looked", RuleLog.DetailSeconds, $"SceneCalm.Looked: done={done}");
        }
    }

    internal void Clear()
    {
        RuleLog.Verbose($"SceneCalm.Clear: {_news} news");
        _done = false;
        _lookedAt = double.NegativeInfinity;
    }
}
