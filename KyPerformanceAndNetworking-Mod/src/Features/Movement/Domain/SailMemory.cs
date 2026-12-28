// SailMemory.cs - Has a sail moved since its cloth was set up? (EXT-03)

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Movement.Domain;

/// <summary>
///     Has a sail moved since its cloth was set up (EXT-03)? Once a second it is set up in any case, so a cloth that
///     was switched off in between gets its values too.
/// </summary>
internal sealed class SailMemory
{
    internal const double AnywaySeconds = 1d;

    private double _at = double.NegativeInfinity;
    private float _position = float.NaN;

    /// <param name="position">0 = furled, 1 = full.</param>
    /// <param name="now">Seconds.</param>
    internal bool MustSet(float position, double now)
    {
        bool must = !Exactly.Same(position, _position) || now - _at >= AnywaySeconds || now < _at;
        if (must)
        {
            _position = position;
            _at = now;
        }

        if (RuleLog.Due("SailMemory.MustSet", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SailMemory.MustSet", RuleLog.DetailSeconds, $"SailMemory.MustSet: position " +
                                                                       $"{position:0.00}, returns {must}");
        }

        return must;
    }
}
