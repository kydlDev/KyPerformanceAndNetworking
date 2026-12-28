// AwakeInsides.cs - In which zones may somebody go into a dungeon soon? (NET-30)

using System.Collections.Generic;
using System.Linq;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Networking.Domain;

/// <summary>
///     In which zones may somebody go into a dungeon soon (NET-30)? The rooms lie high above their entrance, in the
///     same zone. They are awake while any player is in that zone or in one beside it, so a player who runs there has
///     them long before he is at the door.
/// </summary>
internal sealed class AwakeInsides
{
    /// <summary>The game's own limit: everything above it is inside.</summary>
    internal const float InsideFrom = 3000f;

    private const int Beside = 1;
    private readonly HashSet<(int X, int Y)> _awake = new();
    private readonly HashSet<(int X, int Y)> _players = new();

    internal int Count => _awake.Count;

    /// <summary>Where the players are now. Expected outcome: the zones that were quiet until now.</summary>
    internal IReadOnlyList<(int X, int Y)> Players(IReadOnlyCollection<(int X, int Y)> zones)
    {
        var woken = new List<(int X, int Y)>();
        if (!_players.SetEquals(zones))
        {
            _players.Clear();
            _players.UnionWith(zones);
            var now = new HashSet<(int X, int Y)>(_players.SelectMany(Around));
            woken.AddRange(now.Where(zone => !_awake.Contains(zone)));
            _awake.Clear();
            _awake.UnionWith(now);
        }

        if (RuleLog.Due("AwakeInsides.Players", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AwakeInsides.Players", RuleLog.DetailSeconds,
                $"AwakeInsides.Players: {_players.Count} zone(s) with players, {Count} awake, {woken.Count} new");
        }

        return woken;
    }

    internal bool IsAwake(int x, int y)
    {
        return RuleLog.Decision("AwakeInsides.IsAwake", _awake.Contains((x, y)));
    }

    internal void Clear()
    {
        RuleLog.Verbose($"AwakeInsides.Clear: {Count} awake");
        _awake.Clear();
        _players.Clear();
    }

    private static IEnumerable<(int X, int Y)> Around((int X, int Y) zone)
    {
        if (RuleLog.Due("AwakeInsides.Around", RuleLog.DetailSeconds))
        {
            RuleLog.Every("AwakeInsides.Around", RuleLog.DetailSeconds, $"AwakeInsides.Around: {zone}");
        }

        return from x in Enumerable.Range(-Beside, Beside * Units.Twice + 1)
               from y in Enumerable.Range(-Beside, Beside * Units.Twice + 1)
               select (zone.X + x, zone.Y + y);
    }
}
