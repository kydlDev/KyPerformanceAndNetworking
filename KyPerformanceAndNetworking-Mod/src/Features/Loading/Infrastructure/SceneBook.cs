// SceneBook.cs - Knows what is still to be created and what must go, without going through all objects (STR-01).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Knows what is still to be created and what must go, without going through all objects (STR-01). The game goes
///     through everything around the player thirty times a second: with 117,600 objects that took 8 of 24 ms while he
///     stood still, and 19 ms while the place was loading. Here every new or moved record is told about, and a slow
///     look goes round for what nobody told. How an object is created stays the game's own way. Behind a loading screen
///     everything is looked at in one go, and what is near the player comes first (STR-29).
/// </summary>
internal static class SceneBook
{
    // about a quarter of a millisecond
    private const int LooksPerRun = 4000;

    // after one whole round only what nobody told about is missing: 1.6 ms of every frame were spent on that
    private const int LooksAfterwards = 1000;
    private const double RestSeconds = 2d;

    // the game's own pause between two runs, in seconds
    private const float GamePause = 1f / 30f;
    private const double MsPerSecond = 1000d;
    private const float RingMetres = 16f;

    // the game sorts the ones it gets, so it gets a few hundred
    private const int Full = 500;
    private const int Low = 100;

    // a run behind a loading screen makes up to three thousand of them
    private const int FullLoading = 5000;
    private const int LowLoading = 3000;

    // so many runs without a new object: those in front may wait for their ground, others need not
    private const int StuckRuns = 15;

    private static readonly AccessTools.FieldRef<ZDOMan, List<ZDO>[]> Sectors =
        AccessTools.FieldRefAccess<ZDOMan, List<ZDO>[]>("m_objectsBySector");

    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZoneSystem.SectorIndex, List<ZDO>>> Portals =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZoneSystem.SectorIndex, List<ZDO>>>("m_portalObjects");

    private static readonly Action<ZNetScene, List<ZDO>, List<ZDO>> CreateAll =
        AccessTools.MethodDelegate<Action<ZNetScene, List<ZDO>, List<ZDO>>>(
            AccessTools.Method(typeof(ZNetScene), "CreateObjects"));

    private static readonly AccessTools.FieldRef<ZNetScene, float> Timer =
        AccessTools.FieldRefAccess<ZNetScene, float>("m_createDestroyTimer");

    private static readonly CatchUpPace CatchUp = new();
    private static readonly WaitBook<ZDO> NearBook = new();
    private static readonly WaitBook<ZDO> FarBook = new();
    private static readonly List<ZDO> NearFront = new();
    private static readonly List<ZDO> FarFront = new();
    private static readonly HashSet<ZDO> Listed = new(new SameRecord());
    private static readonly ViewOrder Order = new();
    private static readonly List<ZDO> News = new();
    private static Dictionary<uint, bool> _zones = new();
    private static List<uint> _order = new();
    private static (int East, int North, int Near, int Far) _place;
    private static int _idle;
    private static bool _liftDue;
    private static int _looks = LooksPerRun;
    private static int _nextPlace;
    private static int _nextZone;
    private static double _restUntil;

    /// <summary>Off only for a comparison: behind a loading screen the game goes through all itself.</summary>
    internal static bool WhileLoading { get; set; } = true;

    /// <summary>No more objects than this are created; less only for a comparison with equal numbers.</summary>
    internal static int Most { get; set; } = int.MaxValue;

    /// <summary>
    ///     Is asked for every record around the player: does it wait, because a mesh shows it (REN-36)? Null when
    ///     nobody asks.
    /// </summary>
    internal static Func<ZDO, bool> Waits { get; set; }

    /// <summary>Is the book kept now? Then it wants to hear of every record that is new or moved.</summary>
    internal static bool IsOpen { get; private set; }

    /// <summary>So long a run may take while every frame creates something; 0 = the usual way.</summary>
    internal static double CatchUpMs => CatchUp.EveryFrame ? CatchUp.Ms : 0d;

    /// <summary>How many objects near the player are still to be created.</summary>
    internal static int Waiting => NearBook.Count + NearFront.Count;

    /// <summary>Is something right beside the player, or where he runs to, still to be created?</summary>
    internal static bool NearMissing => IsOpen && NearFront.Count > 0 && NearBook.TakenFrom < ViewOrder.UrgentRings;

    /// <summary>Does everything near the player stand there, although far things may still be missing?</summary>
    /// <param name="made">So many objects were made behind this loading screen.</param>
    internal static bool NearIsThere(int made)
    {
        int ring = Math.Min(NearBook.FirstRing(Order), FarBook.FirstRing(Order));
        foreach (ZDO record in NearFront.Where(record => !record.Created && record.IsValid()))
        {
            ring = Math.Min(ring, (int)(Mathf.Sqrt(record.m_tempSortValue) / RingMetres));
        }

        return RuleLog.Decision("SceneBook.NearIsThere", ArrivalRules.NearIsThere(
            IsOpen && _nextZone >= _order.Count, ring, ZNetScene.instance.NrOfInstances(), made));
    }

    /// <summary>Expected outcome: false when one of the parts it needs is off.</summary>
    internal static bool MayRun()
    {
        bool now = (WhileLoading || !SpareTime.Loading) && !CheckMode.On;
        return RuleLog.Decision("SceneBook.MayRun", now &&
                                                    LifecycleRules.IsAttached(LoadingFeature.Removal.State) &&
                                                    LifecycleRules.IsAttached(LoadingFeature.Creation.State));
    }

    // walking up to a base: nearly nothing stands there yet, and much is waiting
    private static void Hurry(int standing)
    {
        bool hurry = NearMissing || (standing < CreationPace.Nearest && Waiting >= CatchUpPace.Much);
        hurry = hurry && !SpareTime.Loading && !ZNet.instance.IsDedicated();
        CatchUp.Look(Time.unscaledDeltaTime * MsPerSecond, hurry, standing + Waiting);

        if (RuleLog.Due("SceneBook.Hurry", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Hurry", RuleLog.DetailSeconds, $"SceneBook.Hurry: {standing} there, {Waiting} " +
                $"wait, hurry={hurry}");
        }
    }

    private static void Lift(Vector3 player)
    {
        bool lifts = _liftDue && SpareTime.Loading && _nextZone >= _order.Count && Arrival.KnowsAll;
        if (lifts)
        {
            _liftDue = false;
            FirstPicture.Lift(NearBook, NearFront, player);
            WaitingAnimals.Lift(NearBook, NearFront, Arrival.Reach);
        }

        if (RuleLog.Due("SceneBook.Lift", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Lift", RuleLog.DetailSeconds, $"SceneBook.Lift: lifts={lifts}, due={_liftDue}");
        }
    }

    /// <summary>One run instead of the game's.</summary>
    internal static void Run(ZNetScene scene)
    {
        Vector3 player = ZNet.instance.GetReferencePosition();
        Vector2s zone = ZoneSystem.GetZone(player);
        SimulationDistance reach = ZNet.instance.GetSyncedSimulationDistance();
        (int, int, int, int) place = (zone.x, zone.y, reach.NearSimulationDistance, reach.TotalSimulationDistance);
        bool fresh = !IsOpen || place != _place;
        if (fresh)
        {
            _place = place;
            Enter(zone, reach);
        }

        Hurry(scene.NrOfInstances());
        LookAround(player);
        News.ForEach(record => Sort(scene, record, player));
        News.Clear();
        Look(scene, player);
        Lift(player);

        int before = NearFront.Count + FarFront.Count;
        if (scene.NrOfInstances() < Most)
        {
            if (before > 0)
            {
                CreateAll(scene, NearFront, FarFront);
            }

            Fill(NearFront, NearBook);
            Fill(FarFront, FarBook);
        }

        ObjectRemoval.RunByPlace(scene, fresh);

        // the game's clock is full again at once, so the next frame brings the next run
        Timer(scene) = CatchUp.EveryFrame ? GamePause : 0f;
        if (RuleLog.Due("SceneBook.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Run", RuleLog.DetailSeconds, $"SceneBook.Run: {before} in front, {Waiting} near " +
                                                                  $"and {FarBook.Count} far wait, zone {_nextZone} " +
                                                                  $"of {_order.Count}, new place={fresh}");
        }
    }

    /// <summary>A record is new, or in another zone since now. It may not know yet what it is.</summary>
    internal static void Tell(ZDO record)
    {
        News.Add(record);
        if (RuleLog.Due("SceneBook.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Tell", RuleLog.DetailSeconds, $"SceneBook.Tell: {News.Count} new");
        }
    }

    /// <summary>A record that waited is looked at again.</summary>
    internal static void Again(ZDO record)
    {
        Listed.Remove(record);
        News.Add(record);
        if (RuleLog.Due("SceneBook.Again", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Again", RuleLog.DetailSeconds, $"SceneBook.Again: {News.Count} new");
        }
    }

    /// <summary>A record that waited becomes an object now.</summary>
    internal static void Create(ZDO record)
    {
        bool can = IsOpen && record.IsValid() && !record.Created && Reaches(record);
        if (can)
        {
            Listed.Add(record);
            Write(record, ZNet.instance.GetReferencePosition());
        }
        else
        {
            Listed.Remove(record);
        }

        ModLog.Verbose($"SceneBook.Create: {record.m_uid}, can={can}");
    }

    /// <summary>Is the record in one of the zones around the player? Far away only what is seen from afar.</summary>
    internal static bool Reaches(ZDO record)
    {
        bool here = _zones.TryGetValue(record.GetSectorIndex().Sector, out bool near) && (near || record.Distant);
        return RuleLog.Decision("SceneBook.Reaches", here);
    }

    /// <summary>The game goes through everything itself again.</summary>
    internal static void Close()
    {
        if (IsOpen)
        {
            ModLog.Verbose($"SceneBook.Close: {Waiting} waited");
            Empty();
            _zones.Clear();
            _order.Clear();
            IsOpen = false;
        }
    }

    // on a dedicated server nobody looks, then all directions are equal
    private static void LookAround(Vector3 player)
    {
        Camera camera = Utils.GetMainCamera();
        Vector3 sight = camera != null ? camera.transform.forward : Vector3.zero;
        Order.Arriving = SpareTime.Loading;
        Order.Look((player.x, player.z), player.y > AwakeInsides.InsideFrom, (sight.x, sight.z),
            Time.unscaledTimeAsDouble);
        if (RuleLog.Due("SceneBook.LookAround", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.LookAround", RuleLog.DetailSeconds, $"SceneBook.LookAround: " +
                                                                         $"camera={camera != null}, something " +
                                                                         $"missing beside the player={NearMissing}");
        }
    }

    // zones that were not in reach before come first: there is what must be created
    private static void Enter(Vector2s zone, SimulationDistance reach)
    {
        Dictionary<uint, bool> before = _zones;
        _zones = ZonesAroundPlayer.Of(zone, reach);
        _order = _zones.Keys.OrderBy(one => before.ContainsKey(one) ? 1 : 0).ToList();
        Empty();
        _nextZone = 0;
        _nextPlace = 0;
        _looks = LooksPerRun;
        IsOpen = true;
        ModLog.Verbose($"SceneBook.Enter: {zone.x}/{zone.y}, {_order.Count} zone(s)");
    }

    private static void Empty()
    {
        if (RuleLog.Due("SceneBook.Empty", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Empty", RuleLog.DetailSeconds, $"SceneBook.Empty: {Listed.Count} listed");
        }

        NearBook.Clear();
        FarBook.Clear();
        NearFront.Clear();
        FarFront.Clear();
        Listed.Clear();
        News.Clear();
        WaitingAnimals.Clear();
        FirstPicture.Clear();
        Order.Calm();
        _idle = 0;
    }

    // some records in each run: after a new place the next round begins at once, otherwise after a rest
    private static void Look(ZNetScene scene, Vector3 player)
    {
        if (_nextZone >= _order.Count && Time.unscaledTimeAsDouble >= _restUntil)
        {
            _nextZone = 0;
            _nextPlace = 0;
            _looks = LooksAfterwards;
        }

        // nobody sees a long frame behind a loading screen
        int left = SpareTime.Loading ? int.MaxValue : _looks;
        while (left > 0 && _nextZone < _order.Count)
        {
            left -= LookAtZone(scene, player, left);
        }

        if (RuleLog.Due("SceneBook.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Look", RuleLog.DetailSeconds, $"SceneBook.Look: at zone {_nextZone}, {left} left");
        }
    }

    // at so many records of the next zone at most; returns how many looks it took
    private static int LookAtZone(ZNetScene scene, Vector3 player, int most)
    {
        var zone = new ZoneSystem.SectorIndex(_order[_nextZone]);
        List<ZDO> all = Sectors(ZDOMan.instance)[zone.Sector];
        if (_nextPlace == 0 && Portals(ZDOMan.instance).TryGetValue(zone, out List<ZDO> portals))
        {
            portals.ForEach(record => Sort(scene, record, player));
        }

        int count = all?.Count ?? 0;
        int end = (int)Math.Min(count, (long)_nextPlace + most);
        int took = Math.Max(0, end - _nextPlace) + 1;
        for (; _nextPlace < end; _nextPlace++)
        {
            if (!all[_nextPlace].Created)
            {
                Sort(scene, all[_nextPlace], player);
            }
        }

        if (_nextPlace >= count)
        {
            _nextPlace = 0;
            _nextZone++;
            _restUntil = Time.unscaledTimeAsDouble + RestSeconds;
        }

        return RuleLog.Decision("SceneBook.LookAtZone", took);
    }

    // a server deletes objects that nobody knows any more, so it gets them too; elsewhere they would wait for ever
    private static bool IsWanted(ZNetScene scene, ZDO record)
    {
        bool wanted = !record.Created && (ZNet.instance.IsServer() || scene.IsPrefabZDOValid(record));
        return RuleLog.Decision("SceneBook.IsWanted", wanted && !IsQuiet(record));
    }

    private static void Enlist(ZDO record, Vector3 player)
    {
        _liftDue = _liftDue || _zones[record.GetSectorIndex().Sector];
        bool later = Waits != null && Waits(record);
        if (!later)
        {
            Write(record, player);
        }

        if (RuleLog.Due("SceneBook.Enlist", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Enlist", RuleLog.DetailSeconds, $"SceneBook.Enlist: {record.m_uid}, " +
                $"later={later}");
        }
    }

    private static void Sort(ZNetScene scene, ZDO record, Vector3 player)
    {
        bool here = record.IsValid() && Reaches(record);
        bool waits = here && IsWanted(scene, record);
        if (waits && Listed.Add(record))
        {
            Enlist(record, player);
        }
        else if (!here && record.Created && scene.FindInstance(record) is { } view && view != null)
        {
            ObjectRemoval.Add(view);
        }
        else
        {
            // it stands there already, or it is none of our business
        }

        if (RuleLog.Due("SceneBook.Sort", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Sort", RuleLog.DetailSeconds, $"SceneBook.Sort: here={here}, waits={waits}");
        }
    }

    private static void Write(ZDO record, Vector3 player)
    {
        Vector3 at = record.GetPosition();
        record.m_tempSortValue = Utils.DistanceSqr(player, at);
        bool near = _zones[record.GetSectorIndex().Sector];
        bool inside = at.y > AwakeInsides.InsideFrom;
        bool floor = near && SpareTime.Loading && record.Type == ZDO.ObjectType.Solid;
        (int, int) cell = floor
            ? ViewOrder.FloorCell((at.x, at.z), inside, (player.x, player.z))
            : ViewOrder.CellOf(at.x, at.z, inside);
        (near ? NearBook : FarBook).Put(near ? (int)record.Type : 0, cell, record);
        WaitingAnimals.Look(record, Order);
        _liftDue = _liftDue || near;
        if (RuleLog.Due("SceneBook.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Write", RuleLog.DetailSeconds, $"SceneBook.Write: near={near}, floor={floor}");
        }
    }

    // the inside of a dungeon nobody is near; another zone of the player looks at everything again
    private static bool IsQuiet(ZDO record)
    {
        Vector3 place = record.GetPosition();
        bool quiet = false;
        if (place.y > AwakeInsides.InsideFrom)
        {
            Vector2s zone = ZoneSystem.GetZone(place);
            quiet = !CreationOrder.IsNearInside(zone.x, zone.y, _place.East, _place.North);
        }

        return RuleLog.Decision("SceneBook.IsQuiet", quiet);
    }

    // what stands there now goes out, and the next ones come in front
    private static void Fill(List<ZDO> front, WaitBook<ZDO> book)
    {
        int before = front.Count;
        front.RemoveAll(IsDone);
        _idle = front.Count < before || before == 0 ? 0 : _idle + 1;
        bool loading = SpareTime.Loading;
        if (book.Count > 0 && (front.Count < (loading ? LowLoading : Low) || _idle >= StuckRuns))
        {
            book.Take(loading ? FullLoading : Full, Order,
                (one, other) => one.m_tempSortValue.CompareTo(other.m_tempSortValue), front);
            _idle = 0;
        }

        if (RuleLog.Due("SceneBook.Fill", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Fill", RuleLog.DetailSeconds, $"SceneBook.Fill: {before} to {front.Count}, " +
                                                                   $"{book.Count} behind");
        }
    }

    private static bool IsDone(ZDO record)
    {
        bool done = record.Created || !record.IsValid() || !Reaches(record);
        if (done)
        {
            Listed.Remove(record);
        }

        return RuleLog.Decision("SceneBook.IsDone", done);
    }
}
