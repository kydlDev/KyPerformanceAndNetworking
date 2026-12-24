// PhysicsBrake.cs - Decides when physics may catch up only a little, so slow frames do not make the next ones slow
// (SIM-25).

namespace KyPerformanceAndNetworking.Features.SlowFrames.Domain;

/// <summary>
///     Decides when physics may catch up only a little (SIM-25). After a slow frame the engine runs several physics
///     steps, which makes the next frame slow too. The brake comes on after several slow frames in a row and goes off
///     after a longer good time.
/// </summary>
internal sealed class PhysicsBrake
{
    internal const double LongFrameMs = 50d;
    internal const int LongFrames = 8;
    internal const int GoodFrames = 120;
    private int _good;
    private int _long;

    internal bool IsOn { get; private set; }

    /// <summary>A frame is over. Expected outcome: whether the brake is on for the next one.</summary>
    /// <param name="frameMs">How long it took.</param>
    /// <param name="allowed">False on a server and behind a loading screen; then the brake is off at once.</param>
    internal bool Frame(double frameMs, bool allowed)
    {
        bool slow = frameMs > LongFrameMs;
        _long = allowed && slow ? _long + 1 : 0;
        _good = slow ? 0 : _good + 1;
        IsOn = allowed && (IsOn ? _good < GoodFrames : _long >= LongFrames);
        if (RuleLog.Due("PhysicsBrake.Frame", RuleLog.StatusSeconds))
        {
            RuleLog.Every("PhysicsBrake.Frame", RuleLog.StatusSeconds,
                $"PhysicsBrake.Frame: {frameMs:0.0}ms, slow in a row={_long}, good in a row={_good} -> {IsOn}");
        }

        return IsOn;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"PhysicsBrake.Clear: was on={IsOn}");
        _good = 0;
        _long = 0;
        IsOn = false;
    }
}
