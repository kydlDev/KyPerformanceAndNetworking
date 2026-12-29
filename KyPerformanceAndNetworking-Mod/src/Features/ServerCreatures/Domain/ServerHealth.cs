// ServerHealth.cs - May the server run creatures now, or is it too slow for that? (OWN-15).

namespace KyPerformanceAndNetworking.Features.ServerCreatures.Domain;

/// <summary>
///     May the server run creatures now, or is it too slow for that? (OWN-15). Ten seconds of slow frames end it; 45
///     good seconds begin it again. After errors in creatures it stays off until the world is left.
/// </summary>
internal sealed class ServerHealth
{
    internal const double SlowSeconds = 10d;
    internal const double GoodSeconds = 45d;
    internal const int MostErrors = 5;
    internal const double ErrorSeconds = 60d;
    private const double SlowFrame = 1d / 18d;
    private const double GoodFrame = 1d / 25d;
    private const double AverageSeconds = 2d;
    private int _errors;
    private double _firstError;
    private double _good;
    private double _slow;

    internal bool Runs { get; private set; } = true;

    internal bool Broken { get; private set; }

    /// <summary>The usual length of a frame, in seconds.</summary>
    internal double Average { get; private set; } = GoodFrame;

    /// <summary>Once per frame. Expected outcome: true when the answer is another one since this frame.</summary>
    internal bool See(double seconds)
    {
        double share = seconds < AverageSeconds ? seconds / AverageSeconds : 1d;
        Average += (seconds - Average) * share;
        _slow = Average > SlowFrame ? _slow + seconds : 0d;
        _good = Average < GoodFrame ? _good + seconds : 0d;
        bool before = Runs;
        Runs = !Broken && (before ? _slow < SlowSeconds : _good >= GoodSeconds);
        return RuleLog.Decision("ServerHealth.See", before != Runs);
    }

    /// <summary>A creature threw an error.</summary>
    internal void Error(double now)
    {
        if (now - _firstError > ErrorSeconds)
        {
            _firstError = now;
            _errors = 0;
        }

        _errors++;
        Broken = Broken || _errors >= MostErrors;
        RuleLog.Verbose($"ServerHealth.Error: {_errors} in a row, broken={Broken}");
    }
}
