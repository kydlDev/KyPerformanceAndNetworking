// PackingPays.cs - Does packing pay for this connection? (NET-10)

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Does packing pay for this connection (NET-10)? After some tries in a row that gained nothing it rests for a
///     while, so that data which is packed already does not cost time again and again.
/// </summary>
internal sealed class PackingPays
{
    internal const int Tries = 5;
    internal const double RestSeconds = 30d;
    private int _failed;
    private double _restUntil = double.NegativeInfinity;

    internal bool MayTry(double now)
    {
        return RuleLog.Decision("PackingPays.MayTry", now >= _restUntil);
    }

    internal void Tried(bool gained, double now)
    {
        _failed = gained ? 0 : _failed + 1;
        if (_failed >= Tries)
        {
            _failed = 0;
            _restUntil = now + RestSeconds;
        }

        if (RuleLog.Due("PackingPays.Tried", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PackingPays.Tried", RuleLog.DetailSeconds, $"PackingPays.Tried: gained={gained}, " +
                                                                      $"{_failed} in vain");
        }
    }
}
