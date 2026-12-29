// SleepingPieces.cs - Building pieces where nothing happens are left out of the checks (SIM-27).

using System;
using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Buildings.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Buildings.Infrastructure;

/// <summary>
///     Building pieces where nothing happens are left out of the checks (SIM-27). They wake up in the same round when a
///     piece near them is placed, falls or carries less, when the ground changes, when they are hit, and when it begins
///     or stops to rain; and after a while in any case.
/// </summary>
internal static class SleepingPieces
{
    /// <summary>What <see cref="Why" /> says about a piece that needs no check now.</summary>
    internal const string Asleep = "asleep";

    private const int MostPieces = 400000;

    // the game does not check a new piece at all in this time
    private const float NewSeconds = 31f;

    private static readonly AccessTools.FieldRef<WearNTear, float> SupportOf = Number("m_support");
    private static readonly AccessTools.FieldRef<WearNTear, float> MadeAt = Number("m_createTime");
    private static readonly AccessTools.FieldRef<WearNTear, float> InRainSince = Number("m_rainTimer");
    private static readonly AccessTools.FieldRef<WearNTear, float> InAsh = Number("m_ashDamageTime");
    private static readonly AccessTools.FieldRef<WearNTear, float> InFire = Number("m_burnDamageTime");
    private static readonly AccessTools.FieldRef<WearNTear, float> InLava = Number("m_lavaTimer");

    private static readonly AccessTools.FieldRef<WearNTear, Heightmap.Biome> LandOf =
        AccessTools.FieldRefAccess<WearNTear, Heightmap.Biome>("m_biome");

    private static readonly Func<WearNTear, float> LeastSupport =
        AccessTools.MethodDelegate<Func<WearNTear, float>>(AccessTools.Method(typeof(WearNTear), "GetMinSupport"));

    private static readonly ChangeGrid Fallen = new();
    private static readonly StirGrid Stirred = new();
    private static readonly Dictionary<int, Rest> Sleepers = new();
    private static int _weather;
    private static bool _wet;

    /// <summary>
    ///     Can it tell when something falls or is placed, and does no other mod wait for the checks we leave out?
    /// </summary>
    internal static bool Works => LifecycleRules.IsAttached(BuildingsFeature.Sleep.State) && NewPieces.Works &&
                                  LifecycleRules.IsAttached(Changes.Pieces.State) && !OthersWait;

    private static bool OthersWait => OtherMods.Use(typeof(WearNTear), "UpdateWear") ||
                                      OtherMods.Use(typeof(WearNTear), "UpdateSupport") ||
                                      OtherMods.Use(typeof(WearNTear), "UpdateCover");

    /// <summary>Rain begins or ends: everybody wakes up.</summary>
    internal static void Look()
    {
        bool wet = EnvMan.IsWet();
        _weather += wet == _wet ? 0 : 1;
        _wet = wet;
        if (RuleLog.Due("SleepingPieces.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SleepingPieces.Look", RuleLog.DetailSeconds, $"SleepingPieces.Look: wet={wet}, " +
                                                                        $"{Sleepers.Count} asleep");
        }
    }

    internal static float Support(WearNTear piece)
    {
        return RuleLog.Decision("SleepingPieces.Support", SupportOf(piece));
    }

    /// <summary>Does this piece sleep on?</summary>
    /// <param name="slept">For how many seconds it has slept.</param>
    internal static bool Sleeps(WearNTear piece, float now, out float slept)
    {
        slept = 0f;
        bool sleeps = false;
        if (Sleepers.TryGetValue(piece.GetInstanceID(), out Rest rest))
        {
            slept = now - rest.Since;
            sleeps = now < rest.Until && rest.Weather == _weather && rest.Stir == StirAt(rest.Place) &&
                     rest.Ground == GroundSupport.RevisionAt(rest.Place);
        }

        if (RuleLog.Due("SleepingPieces.Sleeps", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SleepingPieces.Sleeps", RuleLog.DetailSeconds, $"SleepingPieces.Sleeps: {piece.name}, " +
                                                                          $"slept {slept:0.0}s, returns {sleeps}");
        }

        return sleeps;
    }

    /// <summary>The piece was just checked: it may fall asleep, or its neighbours must be asked.</summary>
    internal static void Checked(WearNTear piece, float supportBefore, float now)
    {
        float support = SupportOf(piece);
        Vector3 place = piece.transform.position;
        float least = LeastSupport(piece);
        float tolerance = PieceRest.Tolerance(least);
        if (Math.Abs(support - supportBefore) > tolerance)
        {
            Stirred.Added(place.x, place.y, place.z, PieceReach.Of(piece));
        }

        // a piece that nothing holds must fall at the next check
        bool busy = Wears(piece) || support < least;
        bool sleeps = PieceRest.MaySleep(supportBefore, support, now - MadeAt(piece), busy, tolerance);
        int id = piece.GetInstanceID();
        if (sleeps)
        {
            if (Sleepers.Count >= MostPieces)
            {
                Sleepers.Clear();
            }

            Sleepers[id] = new Rest
            {
                Since = now,
                Until = now + PieceRest.Longest(WearNTear.GetAllInstances().Count, id),
                Place = place,
                Weather = _weather,
                Stir = StirAt(place),
                Ground = GroundSupport.RevisionAt(place)
            };
        }
        else
        {
            Sleepers.Remove(id);
        }

        if (RuleLog.Due("SleepingPieces.Checked", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SleepingPieces.Checked", RuleLog.DetailSeconds, $"SleepingPieces.Checked: {piece.name}, " +
                                                                           $"support {supportBefore:0.0} -> " +
                                                                           $"{support:0.0}, sleeps={sleeps}");
        }
    }

    /// <summary>The game forgets what holds this piece up, or it was hit.</summary>
    internal static void Wake(WearNTear piece)
    {
        bool slept = Sleepers.Remove(piece.GetInstanceID());
        if (RuleLog.Due("SleepingPieces.Wake", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SleepingPieces.Wake", RuleLog.DetailSeconds, $"SleepingPieces.Wake: {piece.name}, " +
                                                                        $"slept={slept}");
        }
    }

    /// <summary>A piece falls or goes away: all pieces around it are asked again.</summary>
    internal static void Gone(WearNTear piece)
    {
        Vector3 place = piece.transform.position;
        Sleepers.Remove(piece.GetInstanceID());
        Fallen.Added(place.x, place.z);
        if (RuleLog.Due("SleepingPieces.Gone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SleepingPieces.Gone", RuleLog.DetailSeconds, $"SleepingPieces.Gone: {piece.name} at " +
                                                                        $"{place}");
        }
    }

    /// <summary>For tests: does this piece sleep, and if not, why?</summary>
    internal static string Why(WearNTear piece, float now)
    {
        string why = Asleep;
        if (!Sleepers.TryGetValue(piece.GetInstanceID(), out Rest rest))
        {
            why = Wears(piece) ? "it wears" : $"not asleep yet, new={now - MadeAt(piece) < NewSeconds}";
        }
        else if (rest.Weather != _weather)
        {
            why = "the weather changed";
        }
        else if (rest.Stir != StirAt(rest.Place))
        {
            why = "something near it changed";
        }
        else if (rest.Ground != GroundSupport.RevisionAt(rest.Place))
        {
            why = "the ground changed";
        }
        else if (now >= rest.Until)
        {
            why = "it slept long enough";
        }
        else
        {
            // it sleeps
        }

        return RuleLog.Decision("SleepingPieces.Why", why);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SleepingPieces.Forget: {Sleepers.Count} asleep");
        Sleepers.Clear();
        Fallen.Clear();
        Stirred.Clear();
        PieceReach.Forget();
    }

    // all numbers only ever rise, so their sum is another one after any change
    private static int StirAt(Vector3 place)
    {
        return RuleLog.Decision("SleepingPieces.StirAt", Fallen.NumberAt(place.x, place.z) +
                                                         Stirred.NumberAt(place.x, place.y, place.z) +
                                                         NewPieces.NumberAt(place));
    }

    private static bool Wears(WearNTear piece)
    {
        Heightmap.Biome land = LandOf(piece);
        bool result = InRainSince(piece) > 0f || InAsh(piece) > 0f || InFire(piece) > 0f || InLava(piece) > 0f;
        result = result || land is Heightmap.Biome.DeepNorth or Heightmap.Biome.AshLands ||
                 !string.IsNullOrEmpty(piece.m_requiredPersistentEvent);
        return RuleLog.Decision("SleepingPieces.Wears", result);
    }

    private static AccessTools.FieldRef<WearNTear, float> Number(string field)
    {
        ModLog.Verbose($"SleepingPieces.Number: returns {field}");
        return AccessTools.FieldRefAccess<WearNTear, float>(field);
    }

    private record struct Rest
    {
        internal int Ground;
        internal Vector3 Place;
        internal float Since;
        internal int Stir;
        internal float Until;
        internal int Weather;
    }
}
