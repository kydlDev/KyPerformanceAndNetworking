// UploadShare.cs - One upload limit for all players, shared by need (NET-04).

using System;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     One upload limit for all players, shared by need (NET-04). An even split would waste what idle players do not
///     use. When the delay rises for several players at once, it is not their lines but the server's own upload that is
///     full: then the total goes down.
/// </summary>
internal sealed class UploadShare
{
    // the part of an even split that everybody keeps, also with nothing to send
    private const double LeastPart = 0.25d;
    private const double LowestTotal = 131072d;
    private const double Lower = 0.9d;
    private const double Raise = 1.05d;
    private const double CalmSeconds = 5d;

    // one full server line shows in at least this many players, and in at least half of them
    private const int SeveralPlayers = 2;
    private double _calmSince;

    /// <summary>Bytes per second for all players together, as far as it is known by now; 0 = the full limit.</summary>
    internal double Total { get; private set; }

    /// <summary>What an idle and a waiting player may use, in bytes per second.</summary>
    internal static (double Idle, double Waiting) Divide(double total, int players, int waiting)
    {
        double even = total / Math.Max(1, players);
        double idle = waiting == 0 ? even : even * LeastPart;
        double share = waiting == 0 ? even : (total - idle * (players - waiting)) / waiting;
        if (RuleLog.Due("UploadShare.Divide", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UploadShare.Divide", RuleLog.DetailSeconds,
                $"UploadShare.Divide: {total:0}B/s, players={players}, waiting={waiting} -> idle {idle:0}, waiting " +
                $"{share:0}");
        }

        return (idle, share);
    }

    /// <summary>
    ///     A new look at all lines. Expected outcome: the total for the next moment, never above the limit.
    /// </summary>
    /// <param name="now">Seconds.</param>
    /// <param name="limit">What the host allows, in bytes per second.</param>
    /// <param name="players">Players whose line is known.</param>
    /// <param name="trouble">How many of them wait longer than usual.</param>
    /// <param name="sending">Bytes per second that go out to all of them.</param>
    internal double Look(double now, double limit, int players, int trouble, double sending)
    {
        double total = Total <= 0d ? limit : Math.Min(limit, Total);
        bool full = trouble >= SeveralPlayers && trouble * 2 >= players;
        if (full)
        {
            total = Math.Max(Math.Min(limit, LowestTotal), Math.Min(total, sending > 0d ? sending : total) * Lower);
            _calmSince = now;
        }
        else if (now - _calmSince >= CalmSeconds)
        {
            total = Math.Min(limit, total * Raise);
        }
        else
        {
            // not calm for long enough to try more
        }

        Total = total;
        if (RuleLog.Due("UploadShare.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("UploadShare.Look", RuleLog.DetailSeconds,
                $"UploadShare.Look: players={players}, trouble={trouble}, sending={sending:0}B/s, full={full} -> " +
                $"{total:0}B/s of {limit:0}");
        }

        return total;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"UploadShare.Clear: total was {Total:0}B/s");
        Total = 0d;
        _calmSince = 0d;
    }
}
