// WhoKnows.cs - Which players knew an object that is gone now? (NET-43)

using System.Collections.Generic;
using System.Linq;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     Which players knew an object that is gone now (NET-43)? The game forgets that a moment before it tells
///     everybody, so it is written down here in between.
/// </summary>
/// <typeparam name="TThing">The number of an object.</typeparam>
internal sealed class WhoKnows<TThing>
{
    private readonly Dictionary<TThing, HashSet<long>> _players = new();

    internal int Count => _players.Count;

    /// <summary>The object is about to be forgotten.</summary>
    internal void Note(TThing thing, IEnumerable<long> players)
    {
        _players[thing] = new HashSet<long>(players);
        if (RuleLog.Due("WhoKnows.Note", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WhoKnows.Note", RuleLog.DetailSeconds,
                $"WhoKnows.Note: {_players[thing].Count} player(s)");
        }
    }

    /// <summary>
    ///     What of a list this player has to hear. Expected outcome: everything the server knows he has, and everything
    ///     nobody has written down.
    /// </summary>
    internal List<TThing> For(long player, IReadOnlyCollection<TThing> gone)
    {
        var heard = gone.Where(one => !_players.TryGetValue(one, out HashSet<long> knew) || knew.Contains(player))
            .ToList();
        if (RuleLog.Due("WhoKnows.For", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WhoKnows.For", RuleLog.DetailSeconds, $"WhoKnows.For: {heard.Count} of {gone.Count}");
        }

        return heard;
    }

    internal void Clear()
    {
        if (RuleLog.Due("WhoKnows.Clear", RuleLog.DetailSeconds))
        {
            RuleLog.Every("WhoKnows.Clear", RuleLog.DetailSeconds, $"WhoKnows.Clear: {_players.Count} object(s)");
        }

        _players.Clear();
    }
}
