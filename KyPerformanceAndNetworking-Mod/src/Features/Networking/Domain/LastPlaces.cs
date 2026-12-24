// LastPlaces.cs - Where a player was before he jumped to another place, for a few seconds (NET-14).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Where a player was before he jumped to another place (NET-14). For a few seconds he counts at both.
/// </summary>
internal sealed class LastPlaces
{
    internal const double KeepSeconds = 10d;

    // zones; nobody walks or rides further than that between two messages
    private const int Jump = 2;
    private readonly Dictionary<long, Entry> _players = new();

    /// <summary>
    ///     The player is in this zone now. Expected outcome: true when he jumped a moment ago; then the zone he came
    ///     from is given too.
    /// </summary>
    internal bool CameFrom(long player, int x, int y, double now, out int oldX, out int oldY)
    {
        if (!_players.TryGetValue(player, out Entry entry))
        {
            entry = new Entry { X = x, Y = y, Until = double.NegativeInfinity };
            _players[player] = entry;
        }

        if (Math.Max(Math.Abs(entry.X - x), Math.Abs(entry.Y - y)) > Jump)
        {
            entry.OldX = entry.X;
            entry.OldY = entry.Y;
            entry.Until = now + KeepSeconds;
        }

        entry.X = x;
        entry.Y = y;
        oldX = entry.OldX;
        oldY = entry.OldY;
        bool jumped = now < entry.Until;
        if (RuleLog.Due("LastPlaces.CameFrom", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LastPlaces.CameFrom", RuleLog.DetailSeconds, $"LastPlaces.CameFrom: zone {x}/{y} -> " +
                                                                        $"{jumped}");
        }

        return jumped;
    }

    internal void Clear()
    {
        RuleLog.Verbose($"LastPlaces.Clear: {_players.Count} player(s)");
        _players.Clear();
    }

    private sealed class Entry
    {
        internal int OldX { get; set; }

        internal int OldY { get; set; }

        internal double Until { get; set; }

        internal int X { get; set; }

        internal int Y { get; set; }
    }
}
