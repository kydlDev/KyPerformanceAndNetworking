// FarHerdTestHooks.cs - the DrakesTestLab hooks of the scene with a tame herd that goes on living far away.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Integrations.Harmony;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the scene with a tame herd far away (user 2026-12-25). The land around the herd stays
///     alive on this PC, as it does for a server that runs the creatures itself, and as the user's troll mod does it
///     for its trolls: the ground is asked for again and again, the objects join the list of what must exist, and this
///     PC owns them. Together with the lab's second player standing there, every step of every animal has to be sent.
/// </summary>
internal static class FarHerdTestHooks
{
    private const float SeaLevel = 30f;
    private const int Directions = 16;
    private const int ZonesPerSide = 3;
    private const float QuarterTurn = 90f;

    /// <summary>A stake wall is so many metres wide, and a pen reaches so far beyond its animals.</summary>
    internal const float WallMetres = 2f;

    /// <summary>Animals are put so far above the ground, so that they never stand in it.</summary>
    internal const float AboveGround = 0.5f;

    private static readonly Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>> FindObjects =
        AccessTools.MethodDelegate<Action<ZDOMan, Vector2s, List<ZDO>, HashSet<ZoneSystem.SectorIndex>>>(
            AccessTools.Method(typeof(ZDOMan), "FindObjects"));

    private static readonly Action<ZoneSystem, Vector2s> AskForGround = GroundCall();

    private static readonly List<(ZDOID Id, Vector3 Start)> Herd = new();
    private static readonly List<Vector2s> Zones = new();
    private static readonly HashSet<ZoneSystem.SectorIndex> Visited = new();
    private static readonly List<ZDO> Found = new();
    private static bool _visitor;
    private static Vector3 _centre;

    /// Remembers where the player stands: the way back of the portal leads here.
    [TestHook("KyPerformanceAndNetworking.sceneHere")]
    private static string SceneHere()
    {
        return $"scene at {SceneTestHooks.PlaceHere()}";
    }

    /// Through a portal to dry land so far away, in the first direction that has some.
    [TestHook("KyPerformanceAndNetworking.portalToLand")]
    private static bool PortalToLand(float metres)
    {
        Vector3 from = Player.m_localPlayer.transform.position;
        var land = Enumerable.Range(0, Directions).Select(i => i * Mathf.PI * 2f / Directions)
            .Select(turn => from + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * metres)
            .Select(at => new Vector3(at.x, WorldGenerator.instance.GetHeight(at.x, at.z), at.z))
            .Where(at => at.y > SeaLevel + 2f).ToList();
        ModLog.Info($"FarHerdTestHooks.PortalToLand: {land.Count} of {Directions} direction(s) are dry");
        return land.Count > 0 &&
               Player.m_localPlayer.TeleportTo(land[0] + Vector3.up, Quaternion.identity, true);
    }

    /// A tame herd around the player. Returns how many.
    [TestHook("KyPerformanceAndNetworking.herdHere")]
    private static int HerdHere(string prefab, int count)
    {
        HerdEnds();
        _centre = Player.m_localPlayer.transform.position;
        for (int i = 0; i < count; i++)
        {
            float turn = i * Mathf.PI * 2f / count;
            Vector3 at = _centre + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 8f;
            at.y = ZoneSystem.instance.GetGroundHeight(at) + AboveGround;
            AddTame(prefab, at);
        }

        return Herd.Count;
    }

    /// A tame herd close together in a pen of stake walls, in front of the player. Returns how many animals.
    [TestHook("KyPerformanceAndNetworking.herdInPen")]
    private static int HerdInPen(string prefab, int count, float side, int perRow, float first)
    {
        HerdEnds();
        Vector3 from = SceneTestHooks.PlaceHere();
        int rows = (count + perRow - 1) / perRow;
        for (int i = 0; i < count; i++)
        {
            Vector3 at = from + new Vector3((i % perRow - (perRow - 1) / 2f) * side, 0f, first + i / perRow * side);
            at.y = ZoneSystem.instance.GetGroundHeight(at) + AboveGround;
            AddTame(prefab, at);
        }

        PenAround(from + new Vector3(0f, 0f, first), rows, perRow, side);
        return Herd.Count;
    }

    /// <summary>The animals of the herd that are there now.</summary>
    internal static List<GameObject> Objects()
    {
        return Herd.Select(one => ZNetScene.instance.FindInstance(one.Id)).Where(one => one != null).ToList();
    }

    /// <summary>The records of the herd and where each animal was made.</summary>
    internal static List<(ZDO Record, Vector3 Start)> Records()
    {
        return Herd.Select(one => (Record: ZDOMan.instance.GetZDO(one.Id), one.Start))
            .Where(one => one.Record != null).ToList();
    }

    /// How many of the herd are alive and tame.
    [TestHook("KyPerformanceAndNetworking.herdTame")]
    private static int HerdTame()
    {
        return Herd.Select(one => ZNetScene.instance.FindInstance(one.Id)).Where(one => one != null)
            .Select(one => one.GetComponent<Character>()).Count(one => !one.IsDead() && one.IsTamed());
    }

    /// Keeps the land around the herd alive from now on, 3 by 3 zones. Returns the number of zones.
    [TestHook("KyPerformanceAndNetworking.farZonesOn")]
    private static int FarZonesOn()
    {
        Vector2s middle = ZoneSystem.GetZone(_centre);
        Zones.Clear();
        Zones.AddRange(from x in Enumerable.Range(-1, ZonesPerSide)
                       from y in Enumerable.Range(-1, ZonesPerSide)
                       select new Vector2s(middle.x + x, middle.y + y));
        FarZonesTestHook.Attach(AddFarObjects);
        return Zones.Count;
    }

    /// The second player stands in the herd from now on.
    [TestHook("KyPerformanceAndNetworking.visitorAtHerd")]
    private static bool VisitorAtHerd()
    {
        _visitor = true;
        return ZNet.instance.GetPeers().Count > 0;
    }

    /// How many of the herd are there as objects on this PC now. Not who owns them: the game lets go of far animals
    /// every two seconds, until the next look takes them back.
    [TestHook("KyPerformanceAndNetworking.herdLives")]
    private static int HerdLives()
    {
        return Herd.Count(one => ZNetScene.instance.FindInstance(one.Id) != null);
    }

    /// How many of the herd have walked more than a metre since they were made.
    [TestHook("KyPerformanceAndNetworking.herdWalked")]
    private static int HerdWalked()
    {
        return Herd.Count(one =>
            ZDOMan.instance.GetZDO(one.Id) is { } record && Vector3.Distance(record.GetPosition(), one.Start) > 1f);
    }

    /// How many of the herd every other player has heard of. -1 when nobody is there.
    [TestHook("KyPerformanceAndNetworking.herdKnown")]
    private static int HerdKnown()
    {
        List<ZDOMan.ZDOPeer> peers = PeerTestHooks.All();
        return peers.Count == 0 ? -1 : peers.Min(peer => Herd.Count(one => peer.m_zdos.ContainsKey(one.Id)));
    }

    /// Lets the land go and takes the herd away. Returns how many there were.
    [TestHook("KyPerformanceAndNetworking.herdEnds")]
    internal static int HerdEnds()
    {
        int count = Herd.Count;
        FarZonesTestHook.Detach();
        _visitor = false;
        Zones.Clear();
        foreach (ZDO record in Herd.Select(one => ZDOMan.instance.GetZDO(one.Id)).Where(record => record != null))
        {
            record.SetOwner(ZDOMan.GetSessionID());
            ZDOMan.instance.DestroyZDO(record);
        }

        Herd.Clear();
        return count;
    }

    internal static void AddTame(string prefab, Vector3 at)
    {
        GameObject made = Object.Instantiate(ZNetScene.instance.GetPrefab(prefab), at, Quaternion.identity);
        made.GetComponent<Character>().SetTamed(true);
        Herd.Add((made.GetComponent<ZNetView>().GetZDO().m_uid, at));
    }

    /// <summary>A pen around a herd in rows, from the middle of its first row on.</summary>
    internal static void PenAround(Vector3 first, int rows, int perRow, float side)
    {
        float half = side * Units.Half;
        Pen(first + new Vector3(0f, 0f, (rows - 1) * half), perRow * half + WallMetres, rows * half + WallMetres);
    }

    internal static void Pen(Vector3 middle, float halfWidth, float halfDepth)
    {
        for (float x = -halfWidth + 1f; x < halfWidth; x += WallMetres)
        {
            Wall(middle + new Vector3(x, 0f, -halfDepth), 0f);
            Wall(middle + new Vector3(x, 0f, halfDepth), 0f);
        }

        for (float z = -halfDepth + 1f; z < halfDepth; z += WallMetres)
        {
            Wall(middle + new Vector3(-halfWidth, 0f, z), QuarterTurn);
            Wall(middle + new Vector3(halfWidth, 0f, z), QuarterTurn);
        }
    }

    private static void Wall(Vector3 at, float turn)
    {
        GameObject wall = SceneTestHooks.Put("stake_wall", at, ZoneSystem.instance.GetGroundHeight(at), 1, 0);
        wall.transform.rotation = Quaternion.Euler(0f, turn, 0f);
        wall.GetComponent<ZNetView>().GetZDO().SetRotation(wall.transform.rotation);
    }

    // called by the game while the scene runs
    private static void AddFarObjects(List<ZDO> currentNearObjects)
    {
        foreach (Vector2s zone in Zones)
        {
            AskForGround(ZoneSystem.instance, zone);
            if (ZoneSystem.instance.IsZoneLoaded(zone))
            {
                Found.Clear();
                Visited.Clear();
                FindObjects(ZDOMan.instance, zone, Found, Visited);
                currentNearObjects.AddRange(Found);
                Found.Where(record => !record.IsOwner()).ToList()
                    .ForEach(record => record.SetOwner(ZDOMan.GetSessionID()));
            }
        }

        if (_visitor)
        {
            ZNet.instance.GetPeers().ForEach(peer => peer.m_refPos = _centre);
        }
    }

    // it answers whether the ground is new, which nobody needs here
    private static Action<ZoneSystem, Vector2s> GroundCall()
    {
        Func<ZoneSystem, Vector2s, bool> call = AccessTools.MethodDelegate<Func<ZoneSystem, Vector2s, bool>>(
            AccessTools.Method(typeof(ZoneSystem), "PokeLocalZone"));
        return (system, zone) => call(system, zone);
    }
}
