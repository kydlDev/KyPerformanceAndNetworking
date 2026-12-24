// PathAhead.cs - Where a fast player will be in a moment, so the land ahead of him is sent first (NET-02).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Where a fast player will be in a moment (NET-02), from where he was. Somebody who walks or runs gets no lead,
///     and it is never longer than one zone of the map.
/// </summary>
internal sealed class PathAhead
{
    /// <summary>The width of one zone, in metres.</summary>
    internal const double Zone = 64d;

    private const double MeasureSeconds = 0.5d;
    private const double LeadSeconds = 1.5d;

    // faster than anybody runs; and faster than anything sails, so it was a teleport
    private const double Slowest = 8d;
    private const double Fastest = 60d;
    private double _at = double.NegativeInfinity;
    private double _x;
    private double _z;

    /// <summary>Metres to look ahead, along the two directions of the map.</summary>
    internal (float X, float Z) Lead { get; private set; }

    /// <summary>The player is here now. Expected outcome: his lead, new twice a second.</summary>
    internal (float X, float Z) See(float x, float z, double now)
    {
        double passed = now - _at;
        if (passed >= MeasureSeconds)
        {
            double speedX = (x - _x) / passed;
            double speedZ = (z - _z) / passed;
            double speed = Math.Sqrt(speedX * speedX + speedZ * speedZ);
            double seconds = speed is >= Slowest and <= Fastest ? Math.Min(LeadSeconds, Zone / speed) : 0d;
            Lead = ((float)(speedX * seconds), (float)(speedZ * seconds));
            _x = x;
            _z = z;
            _at = now;
        }

        if (RuleLog.Due("PathAhead.See", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PathAhead.See", RuleLog.DetailSeconds, $"PathAhead.See: returns {Lead.X:0.0}, {Lead.Z:0.0}");
        }

        return Lead;
    }
}
