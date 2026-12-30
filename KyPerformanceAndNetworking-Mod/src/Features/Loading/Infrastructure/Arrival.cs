// Arrival.cs - The loading screen of a portal or a login ends when the place is ready (STR-17 to STR-19).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     The loading screen of a portal or a login ends when the place is ready (STR-17 to STR-19). A server with the mod
///     is asked whether it has sent everything near the place; without it, a while without anything new must do.
/// </summary>
internal static class Arrival
{
    internal const string Ability = "arrive-1";

    private const float BedReach = 5f;

    // the game moves the player there two seconds after the screen came up
    private const float NearTarget = 10f;
    private const double MovedAfter = 2d;

    private static readonly AccessTools.FieldRef<Player, Vector3> TeleportTarget =
        AccessTools.FieldRefAccess<Player, Vector3>("m_teleportTargetPos");

    private static readonly Func<Game, Vector3, float, Bed> BedNear =
        AccessTools.MethodDelegate<Func<Game, Vector3, float, Bed>>(AccessTools.Method(typeof(Game), "FindBedNearby"));

    private static readonly ArrivalTimes Times = new();
    private static bool _answered;
    private static bool _asked;
    private static double _bedMissingSince = double.NaN;
    private static double _began = double.NegativeInfinity;
    private static double _floorMissingSince = double.NaN;
    private static double _floorToldAt = double.NegativeInfinity;
    private static double _lastNew;
    private static double _nearAt = double.NaN;
    private static int _lookedFor;
    private static int _question;
    private static int _told;
    private static Vector3 _target;
    private static double _toldAt = double.NegativeInfinity;
    private static double _waited = double.PositiveInfinity;

    private static double Now => Time.realtimeSinceStartupAsDouble;

    /// <summary>So far around the place everything has come from the server, in metres.</summary>
    internal static float Reach { get; private set; } = ArrivalRules.Near;

    /// <summary>
    ///     Is everything near the place known, as far as <see cref="Reach" />? A server without the mod says nothing.
    /// </summary>
    internal static bool KnowsAll => ZNet.instance.IsServer() || _answered ||
                                     (!_asked && Now - _lastNew > ArrivalRules.Quiet);

    /// <summary>
    ///     Has the server said that everything near the place was sent, or is this PC the server? Without the mod on
    ///     the server nobody can know.
    /// </summary>
    internal static bool IsSure => ZNet.instance.IsServer() || _answered;

    /// <summary>The floor of the place did not come in time: it is most likely gone.</summary>
    internal static bool FloorGivenUp { get; private set; }

    /// <summary>May something near the player still come after the loading screen?</summary>
    internal static bool MayStillCome => !IsSure || !SceneBook.NearIsThere(Times.Objects);

    /// <summary>Are far houses that will be seen still missing? Null when nobody draws them (REN-36).</summary>
    internal static Func<bool> LacksPicture { get; set; }

    /// <summary>The loading screen is about to go away.</summary>
    internal static Action Ready { get; set; }

    // the game's clock starts again with every loading screen; it is slower than ours in long frames
    private static bool IsAnother(Vector3 target, double waited)
    {
        return RuleLog.Decision("Arrival.IsAnother", waited < _waited || Vector3.Distance(target, _target) > 1f);
    }

    private static bool HasGround(double waited)
    {
        bool land = waited > ArrivalRules.Shortest && ZoneSystem.instance.IsActiveAreaLoaded();
        if (land)
        {
            Times.Reached("ground", Now);
        }

        return RuleLog.Decision("Arrival.HasGround", land);
    }

    /// <summary>A loading screen is up for this place. Expected outcome: true when it may end now.</summary>
    internal static bool IsReady(Vector3 target, double waited)
    {
        if (IsAnother(target, waited))
        {
            Begin(target, waited);
        }

        _waited = waited;

        bool known = ZNet.instance.IsServer() || _answered;
        bool ground = HasGround(waited) && ZNetScene.instance.IsAreaReady(target);
        if (!ground && waited > ArrivalRules.LookForVanished && _lookedFor != _question)
        {
            _lookedFor = _question;
            BringBack(target);
        }

        bool ready = ArrivalRules.MayEnd(waited, ground, known, Now - _lastNew);
        ArrivalUnits.Arriving.Counter.Count(ready);
        if (ready)
        {
            TellTimes();
            Ready?.Invoke();
        }

        if (RuleLog.Due("Arrival.IsReady", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Arrival.IsReady", RuleLog.DetailSeconds, $"Arrival.IsReady: {target}, waited " +
                                                                    $"{waited:0.0}s, returns {ready}");
        }

        return ready;
    }

    /// <summary>
    ///     The game asks whether the area is ready. Expected outcome: a short teleport, as through the door of a
    ///     dungeon, is looked after like a portal. The game asks for it without our word, and waited for ever for far
    ///     buildings that are only a mesh (test far-meshes, 2026-12-30).
    /// </summary>
    internal static void Notice(Vector3 place)
    {
        Player player = Player.m_localPlayer;
        bool unknown = player != null && player.IsTeleporting() && Vector3.Distance(place, _target) > 1f &&
                       Vector3.Distance(place, TeleportTarget(player)) < 1f;
        if (unknown)
        {
            Begin(place, MovedAfter);
        }

        if (RuleLog.Due("Arrival.Notice", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Arrival.Notice", RuleLog.DetailSeconds, $"Arrival.Notice: {place}, begins={unknown}");
        }
    }

    /// <summary>The server has sent everything near the place of our last question.</summary>
    internal static void Take(ZNetPeer peer, ZPackage package)
    {
        int question = package.ReadInt();
        if (ZNet.instance.IsServer())
        {
            ArrivalDesk.Ask(peer, question, package.ReadVector3());
        }
        else
        {
            // an answer to an earlier question is about another place
            float reach = package.ReadSingle();
            _answered = question == _question;
            Reach = _answered ? reach : Reach;
            Times.Reached("everything sent", Now);
        }

        ModLog.Verbose($"Arrival.Take: question {question} of {_question}, answered={_answered}");
    }

    /// <summary>A record is new or in another zone.</summary>
    internal static void Moved(ZDO record)
    {
        if (!record.Created && !_answered)
        {
            _lastNew = Now;
        }

        if (RuleLog.Due("Arrival.Moved", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Arrival.Moved", RuleLog.DetailSeconds, $"Arrival.Moved: {record.m_uid}, last new at " +
                                                                  $"{_lastNew:0.0}s");
        }
    }

    /// <summary>
    ///     The area is not complete. Expected outcome: true when what is missing will never come (STR-18).
    /// </summary>
    internal static bool GivesUp(Vector3 place)
    {
        bool gives = SpareTime.Loading && Now - _began > ArrivalRules.GiveUp && Vector3.Distance(place, _target) < 1f &&
                     ZoneSystem.instance.IsZoneLoaded(place);
        if (gives && Now - _toldAt > ArrivalRules.GiveUp)
        {
            _toldAt = Now;
            ModLog.Warn($"Some objects cannot be created, the loading screen ends without them: {Missing(place)}");
        }

        if (RuleLog.Due("Arrival.GivesUp", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Arrival.GivesUp", RuleLog.DetailSeconds, $"Arrival.GivesUp: {place}, returns {gives}");
        }

        return gives;
    }

    /// <summary>
    ///     Everything that is known stands there. Expected outcome: true while the server has not said yet that it has
    ///     sent what is near the place: the game ended the screen after eight seconds, and there was grass where the
    ///     floor of the base should have been (user, 2026-12-27).
    /// </summary>
    internal static bool WaitsForServer(Vector3 place)
    {
        bool open = SpareTime.Loading && _asked && !_answered;
        bool waits = open && Vector3.Distance(place, _target) < 1f && Now - _began < ArrivalRules.ServerPatience;
        return RuleLog.Decision("Arrival.WaitsForServer", waits);
    }

    /// <summary>
    ///     Everything that is known stands there, but not the floor of the place (STR-37). Expected outcome: true while
    ///     there is hope.
    /// </summary>
    internal static bool WaitsForFloor(Vector3 place)
    {
        bool here = IsHere(place);
        bool misses = here && FloorProbe.Misses(place);
        _floorMissingSince = misses ? _floorMissingSince : double.NaN;
        _floorMissingSince = misses && double.IsNaN(_floorMissingSince) ? Now : _floorMissingSince;
        bool waits = misses && FloorRules.Waits(IsSure, Now - _floorMissingSince);
        FloorGivenUp = misses && !waits;
        if (waits && Now - _floorToldAt > ArrivalRules.GiveUp)
        {
            _floorToldAt = Now;
            ModLog.Info($"The floor at {place} is not there yet, the loading screen waits for it.");
        }

        return RuleLog.Decision("Arrival.WaitsForFloor", waits);
    }

    private static bool LacksFarHouses()
    {
        return RuleLog.Decision("Arrival.LacksFarHouses", LacksPicture != null && LacksPicture());
    }

    // the loading screen is about this place, and the game knows that the player is there
    private static bool IsHere(Vector3 place)
    {
        bool here = SpareTime.Loading && Vector3.Distance(place, _target) < 1f && ZNet.instance != null;
        here = here && Vector3.Distance(place, ZNet.instance.GetReferencePosition()) < NearTarget;
        return RuleLog.Decision("Arrival.IsHere", here);
    }

    /// <summary>
    ///     The area is not complete. Expected outcome: true when only far things are missing (STR-29).
    /// </summary>
    internal static bool NearIsThere(Vector3 place)
    {
        bool rings = IsHere(place) && SceneBook.NearIsThere(Times.Objects);
        bool animals = rings && (WaitingAnimals.AllThere(Reach) || Now - _began > ArrivalRules.AnimalPatience);
        if (rings)
        {
            Times.Reached("near objects", Now);
            _nearAt = double.IsNaN(_nearAt) ? Now : _nearAt;
        }

        bool lacks = animals && LacksFarHouses();
        bool there = animals && (!lacks || Now - _nearAt > ArrivalRules.PicturePatience);
        if (there)
        {
            Times.Reached("far models", Now);
        }

        return RuleLog.Decision("Arrival.NearIsThere", there);
    }

    /// <summary>
    ///     The area is ready, but the bed is not there. The game would think that somebody removed it and forget the
    ///     spawn point for good (STR-19). Expected outcome: true while there is hope.
    /// </summary>
    internal static bool WaitsForBed(PlayerProfile profile)
    {
        bool missing = profile.HaveCustomSpawnPoint() &&
                       ZNetScene.instance.IsAreaReady(profile.GetCustomSpawnPoint()) &&
                       BedNear(Game.instance, profile.GetCustomSpawnPoint(), BedReach) == null;
        if (!missing)
        {
            _bedMissingSince = double.NaN;
        }
        else if (double.IsNaN(_bedMissingSince))
        {
            _bedMissingSince = Now;
        }
        else
        {
            // it was missing before
        }

        bool waits = missing && Now - _bedMissingSince < ArrivalRules.BedWait;
        if (RuleLog.Due("Arrival.WaitsForBed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Arrival.WaitsForBed", RuleLog.DetailSeconds, $"Arrival.WaitsForBed: missing={missing}, " +
                                                                        $"returns {waits}");
        }

        return waits;
    }

    /// <summary>Objects were made behind the screen.</summary>
    internal static void Created(int count, double ms)
    {
        Times.Created(count, ms);
        if (RuleLog.Due("Arrival.Created", RuleLog.DetailSeconds))
        {
            RuleLog.Every("Arrival.Created", RuleLog.DetailSeconds, $"Arrival.Created: {count} in {ms:0.0} ms");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"Arrival.Forget: question {_question}");
        ArrivalDesk.Forget();
        _began = double.NegativeInfinity;
        _bedMissingSince = double.NaN;
        _waited = double.PositiveInfinity;
        _answered = false;
    }

    /// <summary>The loading screen of a portal is over, by our word or by the game's own.</summary>
    internal static void Ended()
    {
        ModLog.Verbose($"Arrival.Ended: question {_question}, told {_told}");
        TellTimes();
    }

    // one line for each loading screen: what did it wait for?
    private static void TellTimes()
    {
        if (_told != _question)
        {
            _told = _question;
            ModLog.Info($"Loading screen: {Times.Text(Now)}; {ZNetScene.instance.NrOfInstances()} stand there.");
        }
    }

    private static void Begin(Vector3 target, double waited)
    {
        _began = Now - waited;
        Times.Begin(_began);
        _target = target;
        _lastNew = Now;
        _answered = false;
        _nearAt = double.NaN;
        _floorMissingSince = double.NaN;
        FloorGivenUp = false;
        Reach = ArrivalRules.Near;
        _question++;
        ZNetPeer server = ZNet.instance.IsServer() ? null : ZNet.instance.GetServerPeer();
        _asked = Talk.Has(server, Ability);
        if (_asked)
        {
            Talk.Send(server, Ability, package =>
            {
                package.Write(_question);
                package.Write(target);
            });
        }

        ModLog.Verbose($"Arrival.Begin: {target}, question {_question}, asks the server={_asked}");
    }

    // another mod or an error took the object away without telling: the game waits for it for ever (STR-27)
    private static void BringBack(Vector3 place)
    {
        var records = new List<ZDO>();
        ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(place), new SimulationDistance(1, 0), records);
        var vanished = records.Where(record => record.IsValid() && record.Created &&
                                               ZNetScene.instance.FindInstance(record) == null).ToList();
        vanished.ForEach(record => record.Created = false);
        if (vanished.Count > 0)
        {
            ModLog.Info($"{vanished.Count} object(s) near you vanished without a word; they are created again.");
        }

        ModLog.Verbose($"Arrival.BringBack: {vanished.Count} of {records.Count} object(s) at {place}");
    }

    private static string Missing(Vector3 place)
    {
        var records = new List<ZDO>();
        ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(place), new SimulationDistance(1, 0), records);
        string names = string.Join(", ", records
            .Where(record => ZNetScene.instance.IsPrefabZDOValid(record) &&
                             ZNetScene.instance.FindInstance(record) == null)
            .Select(record => ZNetScene.instance.GetPrefab(record.GetPrefab()).name).Distinct().Take(10));
        ModLog.Verbose($"Arrival.Missing: returns {names}");
        return names;
    }
}
