// MapMarkers.cs - The markers of other players on the map move evenly (MOT-08).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Networking.Infrastructure;

/// <summary>
///     The markers of other players on the map move evenly (MOT-08). A server with the mod tells the public places
///     twice a second instead of every two seconds. Each marker belongs to one player here; in the game it belongs to a
///     place in the list, so when somebody leaves, all markers after his slide across the map.
/// </summary>
internal static class MapMarkers
{
    internal const string Ability = "map-1";
    private const float TellEvery = 0.5f;
    private const int MostPlayers = 256;

    // after this long without a message the game's own list counts again
    private const double Fresh = 3d;

    private static readonly Dictionary<ZDOID, Marker> Markers = new();
    private static float _nextTell;

    private static double Now => Time.unscaledTimeAsDouble;

    /// <summary>Once a frame: the server tells where everybody is who shows it.</summary>
    internal static void Round(float now)
    {
        bool tells = now >= _nextTell && ZNet.instance != null && ZNet.instance.IsServer();
        if (tells)
        {
            _nextTell = now + TellEvery;
            var listeners = ZNet.instance.GetPeers().Where(peer => Talk.Has(peer, Ability)).ToList();
            if (listeners.Count > 0)
            {
                List<(ZDOID Who, Vector3 Place)> places = PublicPlaces();
                listeners.ForEach(peer => Talk.Send(peer, Ability, package => Write(package, places)));
            }
        }

        if (RuleLog.Due("MapMarkers.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkers.Round", RuleLog.DetailSeconds, $"MapMarkers.Round: at {now:0}s, tells={tells}");
        }
    }

    /// <summary>The server told where the others are.</summary>
    internal static void Take(ZNetPeer server, ZPackage package)
    {
        int count = ZNet.instance.IsServer() ? 0 : Mathf.Clamp(package.ReadInt(), 0, MostPlayers);
        for (int i = 0; i < count; i++)
        {
            Marker marker = MarkerOf(package.ReadZDOID());
            Vector3 place = package.ReadVector3();
            marker.Slide.Heard(place.x, place.z, Now);
            marker.ToldAt = Now;
        }

        if (RuleLog.Due("MapMarkers.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkers.Take", RuleLog.DetailSeconds, $"MapMarkers.Take: {count} place(s) from " +
                                                                    $"{server.m_uid}");
        }
    }

    /// <summary>After the game placed the markers. Expected outcome: true when one of them moved.</summary>
    internal static bool Place(List<Minimap.PinData> pins, List<ZNet.PlayerInfo> players)
    {
        bool moved = false;
        for (int i = 0; i < Mathf.Min(pins.Count, players.Count); i++)
        {
            Marker marker = MarkerOf(players[i].m_characterID);
            Vector3 listed = players[i].m_position;
            if (Now - marker.ToldAt > Fresh && marker.Listed != listed)
            {
                marker.Slide.Heard(listed.x, listed.z, Now);
            }

            marker.Listed = listed;
            (float east, float north) = marker.Slide.At(Now);
            var place = new Vector3(east, listed.y, north);
            moved |= pins[i].m_pos != place;
            pins[i].m_pos = place;
        }

        NetworkingFeature.Markers.Counter.Count(moved);
        if (RuleLog.Due("MapMarkers.Place", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkers.Place", RuleLog.DetailSeconds, $"MapMarkers.Place: {pins.Count} marker(s), " +
                                                                     $"moved={moved}");
        }

        return moved;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"MapMarkers.Forget: {Markers.Count} marker(s)");
        Markers.Clear();
        _nextTell = 0f;
    }

    // only who shows his place on the map; the game leaves the others out of this list too
    private static List<(ZDOID Who, Vector3 Place)> PublicPlaces()
    {
        List<(ZDOID Who, Vector3 Place)> places = ZNet.instance.GetPeers()
            .Where(peer => peer.IsReady() && peer.m_publicRefPos && !peer.m_characterID.IsNone())
            .Select(peer => (peer.m_characterID, peer.m_refPos)).ToList();
        Player host = Player.m_localPlayer;
        if (host != null && ZNet.instance.IsReferencePositionPublic())
        {
            places.Add((host.GetZDOID(), ZNet.instance.GetReferencePosition()));
        }

        if (RuleLog.Due("MapMarkers.PublicPlaces", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkers.PublicPlaces", RuleLog.DetailSeconds, $"MapMarkers.PublicPlaces: returns " +
                                                                            $"{places.Count}");
        }

        return places;
    }

    private static void Write(ZPackage package, List<(ZDOID Who, Vector3 Place)> places)
    {
        package.Write(places.Count);
        foreach ((ZDOID who, Vector3 place) in places)
        {
            package.Write(who);
            package.Write(place);
        }

        if (RuleLog.Due("MapMarkers.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkers.Write", RuleLog.DetailSeconds, $"MapMarkers.Write: {places.Count} place(s)");
        }
    }

    private static Marker MarkerOf(ZDOID who)
    {
        if (!Markers.TryGetValue(who, out Marker marker))
        {
            // who left long ago does not come back under the same number
            if (Markers.Count > MostPlayers)
            {
                Markers.Clear();
            }

            marker = new Marker();
            Markers[who] = marker;
        }

        if (RuleLog.Due("MapMarkers.MarkerOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MapMarkers.MarkerOf", RuleLog.DetailSeconds, $"MapMarkers.MarkerOf: {Markers.Count} known");
        }

        return marker;
    }

    private sealed class Marker
    {
        internal Vector3 Listed { get; set; } = Vector3.positiveInfinity;
        internal MarkerSlide Slide { get; } = new();
        internal double ToldAt { get; set; } = double.NegativeInfinity;
    }
}
