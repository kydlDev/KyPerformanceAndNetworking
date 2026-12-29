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
    // the game's own pause between two runs, in seconds
    private const float GamePause = 1f / 30f;
    private const float RingMetres = 16f;

    // the game sorts the ones it gets, so it gets a few hundred
    private const int Full = 500;
    private const int Low = 100;

    // a run behind a loading screen makes up to three thousand of them
    private const int FullLoading = 5000;
    private const int LowLoading = 3000;

    // so many runs without a new object: those in front may wait for their ground, others need not
    private const int StuckRuns = 15;

    private static readonly Action<ZNetScene, List<ZDO>, List<ZDO>> CreateAll =
        AccessTools.MethodDelegate<Action<ZNetScene, List<ZDO>, List<ZDO>>>(
            AccessTools.Method(typeof(ZNetScene), "CreateObjects"));

    private static readonly AccessTools.FieldRef<ZNetScene, float> Timer =
        AccessTools.FieldRefAccess<ZNetScene, float>("m_createDestroyTimer");

    private static readonly WaitBook<ZDO> NearBook = new();
    private static readonly WaitBook<ZDO> FarBook = new();
    private static readonly List<ZDO> NearFront = new();
    private static readonly List<ZDO> FarFront = new();
    private static readonly HashSet<ZDO> Listed = new(new SameRecord());
    private static readonly List<ZDO> News = new();
    private static int _idle;
    private static bool _liftDue;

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

    /// <summary>How many objects near the player are still to be created.</summary>
    internal static int Waiting => NearBook.Count + NearFront.Count;

    /// <summary>Is something right beside the player, or where he runs to, still to be created?</summary>
    internal static bool NearMissing => IsOpen && NearFront.Count > 0 && NearBook.TakenFrom < ViewOrder.UrgentRings;

    /// <summary>Does everything near the player stand there, although far things may still be missing?</summary>
    /// <param name="made">So many objects were made behind this loading screen.</param>
    internal static bool NearIsThere(int made)
    {
        int ring = Math.Min(NearBook.FirstRing(SceneSight.Order), FarBook.FirstRing(SceneSight.Order));
        foreach (ZDO record in NearFront.Where(record => !record.Created && record.IsValid()))
        {
            ring = Math.Min(ring, (int)(Mathf.Sqrt(record.m_tempSortValue) / RingMetres));
        }

        return RuleLog.Decision("SceneBook.NearIsThere", ArrivalRules.NearIsThere(
            IsOpen && SceneZones.AllSeen, ring, ZNetScene.instance.NrOfInstances(), made));
    }

    /// <summary>Expected outcome: false when one of the parts it needs is off.</summary>
    internal static bool MayRun()
    {
        bool now = (WhileLoading || !SpareTime.Loading) && !CheckMode.On;
        return RuleLog.Decision("SceneBook.MayRun", now &&
                                                    LifecycleRules.IsAttached(ZoneUnits.Removal.State) &&
                                                    LifecycleRules.IsAttached(ZoneUnits.Creation.State));
    }

    private static void Lift(Vector3 player)
    {
        bool lifts = _liftDue && SpareTime.Loading && SceneZones.AllSeen && Arrival.KnowsAll;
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
        bool fresh = SceneZones.Enter(player, !IsOpen);
        if (fresh)
        {
            Empty();
            IsOpen = true;
        }

        SceneHurry.Look(scene.NrOfInstances());
        SceneSight.Look(player);
        News.ForEach(record => Sort(scene, record, player));
        News.Clear();
        SceneZones.Look(scene, player);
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
        Timer(scene) = SceneHurry.EveryFrame ? GamePause : 0f;
        if (RuleLog.Due("SceneBook.Run", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Run", RuleLog.DetailSeconds, $"SceneBook.Run: {before} in front, {Waiting} near " +
                                                                  $"and {FarBook.Count} far wait, " +
                                                                  $"{SceneZones.Text()}, new place={fresh}");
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
        bool can = IsOpen && record.IsValid() && !record.Created && SceneZones.Reaches(record);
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

    /// <summary>The game goes through everything itself again.</summary>
    internal static void Close()
    {
        if (IsOpen)
        {
            ModLog.Verbose($"SceneBook.Close: {Waiting} waited");
            Empty();
            SceneZones.Forget();
            IsOpen = false;
        }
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
        SceneSight.Order.Calm();
        _idle = 0;
    }

    // a server deletes objects that nobody knows any more, so it gets them too; elsewhere they would wait for ever
    private static bool IsWanted(ZNetScene scene, ZDO record)
    {
        bool wanted = !record.Created && (ZNet.instance.IsServer() || scene.IsPrefabZDOValid(record));
        return RuleLog.Decision("SceneBook.IsWanted", wanted && !SceneZones.IsQuiet(record));
    }

    private static void Enlist(ZDO record, Vector3 player)
    {
        _liftDue = _liftDue || SceneZones.IsNear(record);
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

    /// <summary>One record around the player: must it be created, or removed?</summary>
    internal static void Sort(ZNetScene scene, ZDO record, Vector3 player)
    {
        bool here = record.IsValid() && SceneZones.Reaches(record);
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
        bool near = SceneZones.IsNear(record);
        bool inside = at.y > AwakeInsides.InsideFrom;
        bool floor = near && SpareTime.Loading && record.Type == ZDO.ObjectType.Solid;
        (int, int) cell = floor
            ? ViewOrder.FloorCell((at.x, at.z), inside, (player.x, player.z))
            : ViewOrder.CellOf(at.x, at.z, inside);
        (near ? NearBook : FarBook).Put(near ? (int)record.Type : 0, cell, record);
        WaitingAnimals.Look(record, SceneSight.Order);
        _liftDue = _liftDue || near;
        if (RuleLog.Due("SceneBook.Write", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SceneBook.Write", RuleLog.DetailSeconds, $"SceneBook.Write: near={near}, floor={floor}");
        }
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
            book.Take(loading ? FullLoading : Full, SceneSight.Order,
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
        bool done = record.Created || !record.IsValid() || !SceneZones.Reaches(record);
        if (done)
        {
            Listed.Remove(record);
        }

        return RuleLog.Decision("SceneBook.IsDone", done);
    }
}
