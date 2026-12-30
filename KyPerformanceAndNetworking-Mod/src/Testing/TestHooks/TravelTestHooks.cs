// TravelTestHooks.cs - the DrakesTestLab hooks for ways through the world: on foot, at a portal, on a server.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for ways through the world: far without a loading screen (STR-10), a pair of portals and
///     what is ready behind them (STR-15), and how long a server does not know where the player is (NET-29).
/// </summary>
internal static class TravelTestHooks
{
    private const string PortalPrefab = "portal_wood";
    private const string PortalTag = "KyPAN travel";
    private const string Witness = "wood_floor";
    private const float PortalAway = 2f;
    private const float MetresPerSecond = 40f;
    private const float AboveGround = 1f;
    private const float Jump = 100f;
    private const float MsPerSecond = 1000f;
    private const int ZonesPerSide = 3;
    private const int Directions = 32;
    private const int Rings = 30;
    private const float RingMetres = 64f;
    private const float DryLand = 33f;
    private const float ZoneMetres = 64f;

    private static readonly AccessTools.FieldRef<ZNet, float> ReportClock =
        AccessTools.FieldRefAccess<ZNet, float>("m_periodicSendTimer");

    private static readonly List<ZDOID> Pair = new();
    private static readonly List<int> Told = new();
    private static ZDOID _witness;
    private static bool _walks;
    private static bool _watches;

    /// Moves the player north without a loading screen, 40 m a second just above the ground. Returns the metres.
    [TestHook("KyPerformanceAndNetworking.walkFar")]
    private static float WalkFar(float metres)
    {
        _walks = true;
        Player.m_localPlayer.StartCoroutine(Walk(metres));
        ModLog.Info($"TravelTestHooks.WalkFar: {metres} m from {Player.m_localPlayer.transform.position}");
        return metres;
    }

    /// Through a portal to wild land with trees, at least so many metres away: KyFlat has none. No place of the game
    /// may be in the zones around, nor two zones east of there. Returns where, or "FAIL".
    [TestHook("KyPerformanceAndNetworking.toWildLand")]
    private static string ToWildLand(float metres)
    {
        Vector3 from = SceneTestHooks.PlaceHere();
        var all = Enumerable.Range(0, Directions * Rings).Select(i =>
            {
                float turn = i % Directions * Mathf.PI * 2f / Directions, far = metres + i / Directions * RingMetres;
                Vector3 at = from + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * far;
                at.y = WorldGenerator.instance.GetHeight(at.x, at.z);
                return at;
            })
            .Where(IsWild).OrderBy(at => WoodsAt(at) == Heightmap.Biome.BlackForest ? 0 : 1)
            .ThenBy(PlacesAround).ToList();
        bool goes = all.Count > 0 &&
                    Player.m_localPlayer.TeleportTo(all[0] + Vector3.up, Quaternion.identity, true);
        string text = goes ? $"wild land {WoodsAt(all[0])} at {all[0]}" : $"FAIL: {all.Count} place(s) fit";
        ModLog.Info($"TravelTestHooks.ToWildLand: {text}, {all.Count} place(s) to choose from");
        return text;
    }

    /// Is the way of walkFar over?
    [TestHook("KyPerformanceAndNetworking.walkOver")]
    private static bool WalkOver()
    {
        return !_walks;
    }

    /// A portal in front of the player, one so far east with the same name, and a floor beside that one. Returns 2.
    [TestHook("KyPerformanceAndNetworking.portalPair")]
    private static int PortalPair(float metres)
    {
        PortalsGone();
        Vector3 here = SceneTestHooks.PlaceHere();
        foreach (Vector3 at in new[] { here + new Vector3(0f, 0f, PortalAway), here + new Vector3(metres, 0f, 0f) })
        {
            ZDO portal = Record(PortalPrefab, at);
            portal.Set(ZDOVars.s_tag, PortalTag);
            Pair.Add(portal.m_uid);
        }

        _witness = Record(Witness, here + new Vector3(metres, 0f, PortalAway)).m_uid;
        ModLog.Info($"TravelTestHooks.PortalPair: {Pair.Count} portal(s), {metres} m from each other");
        return Pair.Count;
    }

    /// Has the game connected the two portals?
    [TestHook("KyPerformanceAndNetworking.portalsConnected")]
    private static bool PortalsConnected()
    {
        ZDO first = Pair.Count == 0 ? null : ZDOMan.instance.GetZDO(Pair[0]);
        return first != null && first.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal) == Pair[1];
    }

    /// How many of the nine pieces of ground around the far portal are ready on this PC.
    [TestHook("KyPerformanceAndNetworking.groundAhead")]
    private static int GroundAhead()
    {
        Heightmap model = ZoneSystem.instance.m_zonePrefab.GetComponentInChildren<Heightmap>();
        Vector2s zone = ZoneSystem.GetZone(ZDOMan.instance.GetZDO(Pair[1]).GetPosition());
        int ready = Enumerable.Range(0, ZonesPerSide * ZonesPerSide)
            .Select(i => new Vector2s(zone.x + i % ZonesPerSide - 1, zone.y + i / ZonesPerSide - 1))
            .Count(one => UrgentGround.Look(HeightmapBuilder.instance, new HeightmapBuilder.HMBuildData(
                ZoneSystem.GetZonePos(one), model.m_width, model.m_scale, model.IsDistantLod,
                WorldGenerator.instance)) != null);
        ModLog.Info($"TravelTestHooks.GroundAhead: around {zone.x}/{zone.y}, returns {ready}");
        return ready;
    }

    /// How many other players already have the floor beside the far portal.
    [TestHook("KyPerformanceAndNetworking.otherSideSent")]
    private static int OtherSideSent()
    {
        ZDO floor = ZDOMan.instance.GetZDO(_witness);
        int have = PeerTestHooks.All().Count(peer => !peer.ShouldSend(floor));
        ModLog.Info($"TravelTestHooks.OtherSideSent: {PeerTestHooks.All().Count} player(s), returns {have}");
        return have;
    }

    /// Takes the portals and the floor away, also the far ones. Returns how many.
    [TestHook("KyPerformanceAndNetworking.portalsGone")]
    private static int PortalsGone()
    {
        var records = Pair.Append(_witness).Select(id => id.IsNone() ? null : ZDOMan.instance.GetZDO(id))
            .Where(record => record != null).ToList();
        records.ForEach(WorldRecords.Remove);
        Pair.Clear();
        _witness = ZDOID.None;
        ModLog.Info($"TravelTestHooks.PortalsGone: {records.Count} record(s)");
        return records.Count;
    }

    /// From now on every jump of the player is timed until the server is told the new place. Only on a server.
    [TestHook("KyPerformanceAndNetworking.toldBegin")]
    private static bool ToldBegin()
    {
        Told.Clear();
        bool guest = !ZNet.instance.IsServer();
        if (guest && !_watches)
        {
            _watches = true;
            Game.instance.StartCoroutine(Watch());
        }

        ModLog.Info($"TravelTestHooks.ToldBegin: guest of a server={guest}");
        return guest;
    }

    /// How many jumps were told to the server since toldBegin.
    [TestHook("KyPerformanceAndNetworking.toldCount")]
    private static int ToldCount()
    {
        return Told.Count;
    }

    /// The longest time in ms from a jump until the server was told. -1 without a jump.
    [TestHook("KyPerformanceAndNetworking.toldLongest")]
    private static int ToldLongest()
    {
        int longest = Told.Count == 0 ? -1 : Told.Max();
        ModLog.Info($"TravelTestHooks.ToldLongest: {string.Join(", ", Told)} ms, returns {longest}");
        return longest;
    }

    /// Every time in ms from a jump until the server was told, as text for the report.
    [TestHook("KyPerformanceAndNetworking.toldAll")]
    private static string ToldAll()
    {
        return $"{Told.Count} jump(s): {string.Join(", ", Told)} ms";
    }

    private static Heightmap.Biome WoodsAt(Vector3 at)
    {
        return WorldGenerator.instance.GetBiome(at.x, at.z);
    }

    private static bool HasPlace(Vector2s zone)
    {
        return RuleLog.Decision("TravelTestHooks.HasPlace",
            ZoneSystem.instance.m_locationInstances.ContainsKey(zone));
    }

    // how many of the zones around have a place of the game: the fewer, the better
    private static int PlacesAround(Vector3 at)
    {
        Vector2s zone = ZoneSystem.GetZone(at);
        int places = Enumerable.Range(0, ZonesPerSide * (ZonesPerSide + 1)).Count(i =>
            HasPlace(new Vector2s(zone.x + i / ZonesPerSide - 1, zone.y + i % ZonesPerSide - 1)));
        return RuleLog.Decision("TravelTestHooks.PlacesAround", places);
    }

    private static bool IsWild(Vector3 at)
    {
        Vector3 east = at + new Vector3(2f * ZoneMetres, 0f, 0f);
        bool wild = at.y > DryLand && WorldGenerator.instance.GetHeight(east.x, east.z) > DryLand &&
                    !HasPlace(ZoneSystem.GetZone(at)) && !HasPlace(ZoneSystem.GetZone(east)) &&
                    WoodsAt(at) == WoodsAt(east) &&
                    (WoodsAt(at) == Heightmap.Biome.BlackForest || WoodsAt(at) == Heightmap.Biome.Meadows);
        return RuleLog.Decision("TravelTestHooks.IsWild", wild);
    }

    private static ZDO Record(string prefab, Vector3 at)
    {
        float ground = WorldGenerator.instance.GetHeight(at.x, at.z);
        return SceneTestHooks.Put(prefab, at, ground, 1, 0).GetComponent<ZNetView>().GetZDO();
    }

    private static IEnumerator Walk(float metres)
    {
        Player player = Player.m_localPlayer;
        Rigidbody body = player.GetComponent<Rigidbody>();
        Vector3 from = player.transform.position;
        for (float way = 0f; way < Mathf.Abs(metres); way += MetresPerSecond * Time.deltaTime)
        {
            Vector3 at = from + new Vector3(0f, 0f, Mathf.Sign(metres) * way);
            at.y = WorldGenerator.instance.GetHeight(at.x, at.z) + AboveGround;
            player.transform.position = at;
            body.position = at;
            body.Sleep();
            yield return null;
        }

        _walks = false;
        ModLog.Info($"TravelTestHooks.Walk: from {from} to {player.transform.position}");
    }

    // the game sets the clock of its report back to zero when it tells the server
    private static IEnumerator Watch()
    {
        Vector3 place = ZNet.instance.GetReferencePosition();
        float clock = ReportClock(ZNet.instance);
        float jumped = -1f;
        while (ZNet.instance != null)
        {
            Vector3 now = ZNet.instance.GetReferencePosition();
            float time = ReportClock(ZNet.instance);
            jumped = Vector3.Distance(now, place) > Jump ? Time.unscaledTime : jumped;
            if (jumped >= 0f && time < clock)
            {
                Told.Add(Mathf.RoundToInt((Time.unscaledTime - jumped) * MsPerSecond));
                jumped = -1f;
            }

            place = now;
            clock = time;
            yield return null;
        }

        _watches = false;
        ModLog.Info($"TravelTestHooks.Watch: ends after {Told.Count} jump(s)");
    }
}
