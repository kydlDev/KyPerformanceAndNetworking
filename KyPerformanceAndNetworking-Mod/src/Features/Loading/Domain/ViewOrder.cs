// ViewOrder.cs - What is needed first: around the player, where he runs to, what he looks at, the rest (STR-30).

using System;
using System.Collections.Generic;

namespace KyPerformanceAndNetworking.Features.Loading.Domain;

/// <summary>
///     What is needed first (STR-30)? Everything around the player and around the place he runs to, in all directions,
///     because he can turn faster than anything is created. Farther away what he looks at comes before what is behind
///     him. What is behind him is never left out, it only waits a little longer. It is asked anew for every few hundred
///     objects, so the order follows him when he turns or runs (user, 2026-12-27).
/// </summary>
internal sealed class ViewOrder
{
    /// <summary>The side of a cell, in metres.</summary>
    internal const float CellMetres = 16f;

    /// <summary>So many rings around him come first in all directions: he needs eleven seconds to run that
    /// far.</summary>
    internal const int AroundRings = 5;

    /// <summary>
    ///     And while the rest of a base comes after a loading screen: then the picture is complete sooner.
    /// </summary>
    internal const int AroundRingsAfterArrival = 2;

    /// <summary>What is behind him waits as if it were so many rings farther away.</summary>
    internal const int BehindRings = 6;

    /// <summary>Something missing nearer than this gets the full time of a run, also in a city.</summary>
    internal const int UrgentRings = 3;

    // no floor piece reaches farther than that from its middle to the feet of an animal, in metres
    private const float FloorReach = 6f;

    // up to this ring none of the cells beside a cell can be one that waits longer because it is out of sight
    private const int ArrivingRings = 2;

    // the insides of dungeons lie high above the same place, so they get cells of their own
    private const int InsideCells = 10000;

    // the cosine of 70 degrees: half of a very wide picture is 57, and a cell reaches over the edge
    private const float HalfPicture = 0.34f;

    // where he will be in two seconds; faster than this is a teleport
    private const float AheadSeconds = 2f;
    private const float FastestRun = 30f;
    private const double LeastSeconds = 0.05d;

    private readonly HashSet<(int East, int North)> _animals = new();
    private readonly HashSet<(int East, int North)> _hurried = new();
    private readonly Dictionary<(int East, int North), int> _shown = new();
    private (float East, float North) _ahead;
    private (float East, float North) _here;
    private bool _looks;
    private double _lookedAt = double.NegativeInfinity;
    private (float East, float North) _sight;

    /// <summary>Off only for a comparison: then all directions are equal.</summary>
    internal static bool On { get; set; } = true;

    /// <summary>So many rings around him are the same in all directions now.</summary>
    internal int EqualRings { get; set; } = AroundRings;

    /// <summary>
    ///     Is a loading screen up? Then what stands near the player waits only for the floors that can reach under it:
    ///     for the last chest 32 m away all walls of the next rings had to stand, 58,000 objects (2026-12-27).
    /// </summary>
    internal bool Arriving { get; set; }

    /// <summary>
    ///     The cell a floor counts for behind a loading screen: of all cells it can reach into, the nearest to the
    ///     player. So what stands in a cell needs no floor of a cell farther away.
    /// </summary>
    /// <param name="at">The middle of the floor, in metres.</param>
    /// <param name="inside">Is it inside a dungeon?</param>
    /// <param name="player">Where the player is, in metres.</param>
    internal static (int East, int North) FloorCell((float East, float North) at, bool inside,
        (float East, float North) player)
    {
        double eastLow = Math.Floor((at.East - FloorReach) / CellMetres);
        double eastHigh = Math.Floor((at.East + FloorReach) / CellMetres);
        double northLow = Math.Floor((at.North - FloorReach) / CellMetres);
        double northHigh = Math.Floor((at.North + FloorReach) / CellMetres);
        double east = Math.Max(eastLow, Math.Min(eastHigh, Math.Floor(player.East / CellMetres)));
        double north = Math.Max(northLow, Math.Min(northHigh, Math.Floor(player.North / CellMetres)));
        return RuleLog.Decision("ViewOrder.FloorCell", ((int)east, (int)north + (inside ? InsideCells : 0)));
    }

    /// <summary>The cell of a place.</summary>
    internal static (int East, int North) CellOf(float east, float north, bool inside)
    {
        int row = (int)Math.Floor(north / CellMetres) + (inside ? InsideCells : 0);
        return RuleLog.Decision("ViewOrder.CellOf", ((int)Math.Floor(east / CellMetres), row));
    }

    /// <summary>Tells where the player is and where he looks to; how he moves follows from the last time.</summary>
    /// <param name="here">His place, in metres.</param>
    /// <param name="inside">Is he inside a dungeon?</param>
    /// <param name="sight">Where he looks to; 0, 0 when nobody looks.</param>
    /// <param name="now">Seconds.</param>
    internal void Look((float East, float North) here, bool inside, (float East, float North) sight, double now)
    {
        (float East, float North) place = (here.East, here.North + (inside ? InsideCells * CellMetres : 0f));
        double passed = now - _lookedAt;
        if (passed >= LeastSeconds)
        {
            float east = (float)((place.East - _here.East) / passed);
            float north = (float)((place.North - _here.North) / passed);
            bool runs = east * east + north * north <= FastestRun * FastestRun;
            _ahead = runs ? (place.East + east * AheadSeconds, place.North + north * AheadSeconds) : place;
            _here = place;
            _lookedAt = now;
        }

        float length = (float)Math.Sqrt(sight.East * sight.East + sight.North * sight.North);
        _looks = length > 0f;
        _sight = _looks ? (sight.East / length, sight.North / length) : (0f, 0f);
        _shown.Clear();
        if (RuleLog.Due("ViewOrder.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ViewOrder.Look", RuleLog.DetailSeconds, $"ViewOrder.Look: at {_here}, soon at {_ahead}, " +
                                                                   $"looks to {_sight}");
        }
    }

    /// <summary>
    ///     An animal waits here: the cells its floor can lie in count as the innermost ring, so the floor comes first
    ///     and then the animal itself. Only near the player.
    /// </summary>
    internal void Hurry((float East, float North) at, bool inside)
    {
        (int East, int North) cell = CellOf(at.East, at.North, inside);
        for (int east = -1; east <= 1; east++)
        {
            for (int north = -1; north <= 1; north++)
            {
                // all of them: a loose item in the cell of the animal needs its floor too
                _hurried.Add((cell.East + east, cell.North + north));
            }
        }

        _animals.Add(cell);
        _shown.Clear();
        if (RuleLog.Due("ViewOrder.Hurry", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ViewOrder.Hurry", RuleLog.DetailSeconds, $"ViewOrder.Hurry: {cell}, {_hurried.Count} in " +
                                                                    $"all");
        }
    }

    /// <summary>Another place: nothing is in a hurry.</summary>
    internal void Calm()
    {
        RuleLog.Verbose($"ViewOrder.Calm: {_hurried.Count} cell(s)");
        _animals.Clear();
        _hurried.Clear();
        _shown.Clear();
    }

    /// <summary>
    ///     How far is the nearest edge of a cell from the player, or from where he will be soon? In rings of 16 m.
    /// </summary>
    internal int Ring((int East, int North) cell)
    {
        return RuleLog.Decision("ViewOrder.Ring", Math.Min(Rings(cell, _here), Rings(cell, _ahead)));
    }

    /// <summary>The higher ones come first, see <see cref="CreationOrder" />.</summary>
    internal int Rank(int kind, (int East, int North) cell)
    {
        // what stands on a floor waits for the floors of all cells beside its own, also when those are out of sight
        int beside = Shown(cell);
        bool animal = beside == 0 && _animals.Contains(cell);
        for (int east = -1; east <= 1 && !animal; east++)
        {
            for (int north = -1; north <= 1; north++)
            {
                beside = Math.Max(beside, Shown((cell.East + east, cell.North + north)));
            }
        }

        bool near = Arriving && Shown(cell) <= ArrivingRings && !_hurried.Contains(cell);
        beside = near ? Shown(cell) : beside;
        return RuleLog.Decision("ViewOrder.Rank", CreationOrder.Rank(kind, Shown(cell), beside));
    }

    // the ring that counts: farther away for what is not in the picture
    private int Shown((int East, int North) cell)
    {
        if (!_shown.TryGetValue(cell, out int ring))
        {
            int real = Ring(cell);
            bool later = On && real >= EqualRings && !IsInPicture(cell);
            ring = later ? real + BehindRings : real;
            ring = real < AroundRings && _hurried.Contains(cell) ? 0 : ring;
            _shown[cell] = ring;
        }

        return RuleLog.Decision("ViewOrder.Shown", ring);
    }

    private bool IsInPicture((int East, int North) cell)
    {
        float east = (cell.East + 0.5f) * CellMetres - _here.East;
        float north = (cell.North + 0.5f) * CellMetres - _here.North;
        float along = east * _sight.East + north * _sight.North;
        bool inside = !_looks || along >= HalfPicture * Math.Sqrt(east * east + north * north);
        return RuleLog.Decision("ViewOrder.IsInPicture", inside);
    }

    private static int Rings((int East, int North) cell, (float East, float North) from)
    {
        const float half = CellMetres / 2f;
        float east = Math.Max(0f, Math.Abs(cell.East * CellMetres + half - from.East) - half);
        float north = Math.Max(0f, Math.Abs(cell.North * CellMetres + half - from.North) - half);
        return RuleLog.Decision("ViewOrder.Rings", (int)(Math.Sqrt(east * east + north * north) / CellMetres));
    }
}
