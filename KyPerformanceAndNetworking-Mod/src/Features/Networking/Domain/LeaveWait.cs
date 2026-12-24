// LeaveWait.cs - How long to wait for the last data before the connection is closed (NET-16).

using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>How long to wait for the last data before the connection is closed (NET-16).</summary>
internal sealed class LeaveWait
{
    /// <summary>Nobody waits longer than this to get out, in seconds.</summary>
    internal const double Longest = 5d;

    /// <summary>Without any progress for so long the other side is gone.</summary>
    internal const double Patience = 1.5d;

    private double _better;
    private int _least = int.MaxValue;

    /// <summary>Expected outcome: true while bytes are on their way and still get fewer.</summary>
    internal bool GoesOn(int bytes, double waited)
    {
        if (bytes < _least)
        {
            _least = bytes;
            _better = waited;
        }

        bool goesOn = bytes > 0 && waited < Longest && waited - _better < Patience;
        if (RuleLog.Due("LeaveWait.GoesOn", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LeaveWait.GoesOn", RuleLog.DetailSeconds,
                $"LeaveWait.GoesOn: {bytes} bytes after {waited:0.00}s, returns {goesOn}");
        }

        return goesOn;
    }
}
