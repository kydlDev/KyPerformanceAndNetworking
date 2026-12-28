// PortalAhead.cs - Who stands at a portal gets the other side with bandwidth that nobody needs (STR-15). Off by
// default.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Who stands at a portal gets the other side with bandwidth that nobody needs (STR-15), so the loading screen is
///     shorter. The server sends its objects once everything around the player has been sent; the player's PC prepares
///     the ground. When he walks away it ends.
/// </summary>
internal static class PortalAhead
{
    private const int ZoneAndNeighbours = 9;
    private const float Reach = 6f;
    private const float LookEvery = 1f;

    // for another place the server looks through everything there again
    private const float TurnEvery = 0.2f;

    private static readonly Dictionary<ZNetPeer, (Vector3? Goal, float Until, float NextTurn)> Goals = new();
    private static float _nextLook;

    /// <summary>
    ///     For the server: where will this player go? Expected outcome: null when he stands at no portal.
    /// </summary>
    internal static Vector3? GoalOf(ZNetPeer peer)
    {
        if (!Goals.TryGetValue(peer, out (Vector3? Goal, float Until, float NextTurn) known) ||
            Time.time >= known.Until)
        {
            ZDO character = peer.m_characterID.IsNone() ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
            known = (character == null ? null : OtherSide(character.GetPosition()), Time.time + LookEvery, 0f);
        }

        bool turn = known.Goal != null && Time.time >= known.NextTurn;
        known.NextTurn = turn ? Time.time + TurnEvery : known.NextTurn;
        Goals[peer] = known;

        PortalFeature.Ahead.Counter.Count(turn);
        if (RuleLog.Due("PortalAhead.GoalOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PortalAhead.GoalOf", RuleLog.DetailSeconds, $"PortalAhead.GoalOf: {peer.m_playerName}, " +
                                                                       $"goal {known.Goal}, turn={turn}");
        }

        return turn ? known.Goal : null;
    }

    /// <summary>For the player's PC: the ground of the other side.</summary>
    internal static void Round(float now)
    {
        Player player = Player.m_localPlayer;
        if (now >= _nextLook && player != null && !player.IsTeleporting())
        {
            _nextLook = now + LookEvery;
            Vector3? goal = OtherSide(player.transform.position);
            if (goal != null)
            {
                OrderGround(ZoneSystem.GetZone(goal.Value));
            }
        }

        if (RuleLog.Due("PortalAhead.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PortalAhead.Round", RuleLog.DetailSeconds, $"PortalAhead.Round: at {now:0}s, next look at " +
                                                                      $"{_nextLook:0}s");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"PortalAhead.Forget: {Goals.Count} player(s)");
        Goals.Clear();
        _nextLook = 0f;
    }

    private static Vector3? OtherSide(Vector3 place)
    {
        ZDO portal = ZDOMan.instance.GetPortals().Values.SelectMany(zone => zone)
            .FirstOrDefault(one => Vector3.Distance(one.GetPosition(), place) < Reach);
        ZDOID other = portal == null
            ? ZDOID.None
            : portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
        ZDO end = other.IsNone() ? null : ZDOMan.instance.GetZDO(other);
        if (RuleLog.Due("PortalAhead.OtherSide", RuleLog.DetailSeconds))
        {
            RuleLog.Every("PortalAhead.OtherSide", RuleLog.DetailSeconds, $"PortalAhead.OtherSide: at a " +
                                                                          $"portal={portal != null}, other side " +
                                                                          $"known={end != null}");
        }

        return end?.GetPosition();
    }

    // asking whether it is ready orders it; the thread keeps finished pieces until somebody takes them
    private static void OrderGround(Vector2s zone)
    {
        Heightmap model = ZoneSystem.instance.m_zonePrefab.GetComponentInChildren<Heightmap>();
        int ready = 0;
        for (int i = 0; i < ZoneAndNeighbours; i++)
        {
            Vector3 center = ZoneSystem.GetZonePos(new Vector2s(zone.x + i % 3 - 1, zone.y + i / 3 - 1));
            ready += HeightmapBuilder.instance.IsTerrainReady(center, model.m_width, model.m_scale, model.IsDistantLod,
                WorldGenerator.instance)
                ? 1
                : 0;
        }

        ModLog.Verbose($"PortalAhead.OrderGround: {ready} of 9 pieces around {zone.x}/{zone.y} are ready");
    }
}
