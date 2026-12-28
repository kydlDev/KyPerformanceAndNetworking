// PlayerSpots.cs - Where all players are, read once per step (SIM-10).

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Features.Creatures.Infrastructure;

/// <summary>
///     Where all players are, read once per step (SIM-10). Sleeping creatures, spawners, portals and many others ask
///     for the nearest player all the time, and the game reads every position from the engine again for each of them.
/// </summary>
internal static class PlayerSpots
{
    private static readonly List<(Player Player, Vector3 Place)> Spots = new();
    private static int _frame = -1;
    private static float _step = -1f;

    /// <summary>The game's own rule: the nearest one closer than the range, the first one of equals.</summary>
    internal static Player Nearest(Vector3 point, float range)
    {
        Refresh();
        Player nearest = null;
        float least = float.MaxValue;
        foreach ((Player player, Vector3 place) in Spots)
        {
            float distance = Vector3.Distance(place, point);
            if (distance < least && distance < range)
            {
                least = distance;
                nearest = player;
            }
        }

        if (RuleLog.Due("PlayerSpots.Nearest", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayerSpots.Nearest", RuleLog.DetailSeconds, $"PlayerSpots.Nearest: {Spots.Count} " +
                                                                        $"player(s), found={nearest != null}");
        }

        return nearest;
    }

    internal static bool AnyWithin(Vector3 point, float range)
    {
        Refresh();
        bool any = Spots.Exists(spot => Vector3.Distance(spot.Place, point) < range);
        if (RuleLog.Due("PlayerSpots.AnyWithin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayerSpots.AnyWithin", RuleLog.DetailSeconds, $"PlayerSpots.AnyWithin: {Spots.Count} " +
                                                                          $"player(s), returns {any}");
        }

        return any;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PlayerSpots.Forget: {Spots.Count} player(s)");
        Spots.Clear();
        _frame = -1;
    }

    // a player who joined or left in this very step changes the number
    private static void Refresh()
    {
        List<Player> players = Player.GetAllPlayers();
        bool known = _frame == Time.frameCount && Exactly.Same(_step, Time.fixedTime) && Spots.Count == players.Count;
        if (!known)
        {
            Spots.Clear();
            players.ForEach(player => Spots.Add((player, player.transform.position)));
            _frame = Time.frameCount;
            _step = Time.fixedTime;
        }

        CreaturesFeature.Players.Counter.Count(known);
        if (RuleLog.Due("PlayerSpots.Refresh", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PlayerSpots.Refresh", RuleLog.DetailSeconds, $"PlayerSpots.Refresh: known={known}, " +
                                                                        $"{Spots.Count} player(s)");
        }
    }
}
