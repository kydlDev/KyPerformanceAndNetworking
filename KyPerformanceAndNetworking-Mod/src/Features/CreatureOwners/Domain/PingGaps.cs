// PingGaps.cs - Did the game of a player without the mod stand still? His signs of life tell it (OWN-09).

using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.CreatureOwners.Domain;

/// <summary>
///     Did the game of a player without the mod stand still (OWN-09)? Every game sends a sign of life once a second.
///     One that comes much later was held back by a frozen game or a bad line, and both are bad for the creatures he
///     runs.
/// </summary>
internal sealed class PingGaps
{
    /// <summary>A sign of life later than this counts as a pause, in seconds.</summary>
    internal const double LongGap = 1.6d;

    /// <summary>After a frame of the server longer than this nothing can be said about others.</summary>
    internal const double OwnFrame = 0.2d;

    private readonly Dictionary<long, (double Last, int Pauses)> _players = new();

    /// <param name="player">Who.</param>
    /// <param name="since">Seconds since his last sign of life.</param>
    /// <param name="ownFrame">Seconds the server's own frame took.</param>
    internal void See(long player, double since, double ownFrame)
    {
        (double last, int pauses) = _players.TryGetValue(player, out (double Last, int Pauses) known) ? known : (0d, 0);
        bool came = since < last;
        bool pause = came && last > LongGap && ownFrame < OwnFrame;
        _players[player] = (since, pauses + (pause ? 1 : 0));
        if (RuleLog.Due("PingGaps.See", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PingGaps.See", RuleLog.DetailSeconds, $"PingGaps.See: {since:0.0}s, came={came}, " +
                                                                 $"pause={pause}");
        }
    }

    /// <summary>His pauses since the last time somebody asked.</summary>
    internal int Take(long player)
    {
        (double last, int pauses) = _players.TryGetValue(player, out (double Last, int Pauses) known) ? known : (0d, 0);
        _players[player] = (last, 0);
        return RuleLog.Decision("PingGaps.Take", pauses);
    }

    internal void Clear()
    {
        RuleLog.Verbose($"PingGaps.Clear: {_players.Count} player(s)");
        _players.Clear();
    }
}
