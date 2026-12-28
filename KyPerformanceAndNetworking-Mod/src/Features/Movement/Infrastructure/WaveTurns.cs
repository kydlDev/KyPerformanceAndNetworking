// WaveTurns.cs - The height of the waves is calculated once per physics step, not once per picture (SIM-15).

using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Movement.Infrastructure;

/// <summary>
///     The height of the waves is calculated once per physics step, not once per picture (SIM-15). It takes 40 sines
///     for everything that is in water, and only the physics step uses it, 50 times a second.
/// </summary>
internal static class WaveTurns
{
    private static int _frame = -1;
    private static bool _needed = true;
    private static float _step = -1f;

    /// <summary>
    ///     Has a physics step used the heights since they were calculated? The same for all water of a frame.
    /// </summary>
    internal static bool IsNeeded()
    {
        if (_frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            _needed = !Exactly.Same(Time.fixedTime, _step);
            _step = Time.fixedTime;
        }

        MovementFeature.Waves.Counter.Count(_needed);
        if (RuleLog.Due("WaveTurns.IsNeeded", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WaveTurns.IsNeeded", RuleLog.DetailSeconds, $"WaveTurns.IsNeeded: step at {_step:0.00}s, " +
                                                                       $"returns {_needed}");
        }

        return _needed;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"WaveTurns.Forget: last step at {_step:0.00}s");
        _frame = -1;
        _step = -1f;
        _needed = true;
    }
}
