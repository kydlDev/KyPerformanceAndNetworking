// EffectTurns.cs - How many effects does a moment with very many actions show? (EXT-02, SIM-23)

namespace KyPerformanceAndNetworking.Features.MassActions.Domain;

/// <summary>
///     How many effects does a moment with very many actions show (EXT-02, SIM-23)? A hundred bursts of dust in one
///     place look and sound like ten, but cost ten times as much.
/// </summary>
internal sealed class EffectTurns
{
    internal const int PerFrame = 3;
    internal const int PerSecond = 40;
    private int _frame = -1;
    private int _inFrame;
    private int _inSecond;
    private double _second = double.NegativeInfinity;

    internal bool MayShow(int frame, double now)
    {
        _inFrame = frame == _frame ? _inFrame : 0;
        _frame = frame;
        if (now - _second >= 1d)
        {
            _second = now;
            _inSecond = 0;
        }

        bool may = _inFrame < PerFrame && _inSecond < PerSecond;
        _inFrame += may ? 1 : 0;
        _inSecond += may ? 1 : 0;
        if (RuleLog.Due("EffectTurns.MayShow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("EffectTurns.MayShow", RuleLog.DetailSeconds, $"EffectTurns.MayShow: {_inFrame} in this " +
                                                                        $"frame, {_inSecond} in this second, returns " +
                                                                        $"{may}");
        }

        return may;
    }
}
