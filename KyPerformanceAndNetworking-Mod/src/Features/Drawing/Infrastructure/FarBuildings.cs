// FarBuildings.cs - Buildings are drawn as blocks instead of thousands of single pieces (REN-02, REN-21).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Buildings are drawn as blocks instead of thousands of single pieces (REN-02). The engine looks at every piece
///     for the picture and again for every shadow; with one model per material and block that is a fraction. Every
///     block is compared with its pieces again and again (REN-21); after any difference the single pieces are back.
/// </summary>
internal static class FarBuildings
{
    private const int PiecesPerFrame = 200;
    private const int PartsPerFrame = 100;
    private const double FindSeconds = 2d;
    private const double CompareSeconds = 8d;
    private const int CellsPerFrame = 20;
    private const double BuildMs = 2d;
    private const float SearchSeconds = 0.1f;
    private const long Megabyte = 1024L * 1024L;
    private const long MostMegabytes = 2048L;

    private static readonly Dictionary<(int, int, int), BuildingCell> Cells = new();
    private static readonly Dictionary<WearNTear, BuildingCell> Homes = new();
    private static readonly List<BuildingCell> InTurn = new();
    private static readonly Stopwatch Clock = new();
    private static readonly TurnPace Finding = new(FindSeconds, PiecesPerFrame);
    private static readonly TurnPace Comparing = new(CompareSeconds, PartsPerFrame);
    private static int _nextPiece;
    private static int _nextCell;
    private static int _compared;
    private static float _searchAt;
    private static BuildingCell _building;
    private static IEnumerator<int> _steps;

    /// <summary>
    ///     Off only for a comparison: blocks get what time is left, and every new thing takes its block apart.
    /// </summary>
    internal static bool JoinEarly { get; set; } = true;

    /// <summary>A test may give the blocks another limit; 0 is the usual one, -1 allows none.</summary>
    internal static long TestMegabytes { get; set; }

    /// <summary>
    ///     Nearer blocks show their single pieces, because the player has a building tool in his hand (REN-16).
    /// </summary>
    internal static float ToolReach { get; set; }

    private static bool HasScreen { get; } = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        bool works = HasScreen && camera != null && !SpareTime.Loading;
        if (HasScreen && RecordBlocks.On)
        {
            RecordBlocks.Round(now);
        }

        if (works)
        {
            FindPieces(now);
            Look(camera.transform.position, now);
            Compare(now);
            Build(camera, now);
        }

        if (RuleLog.Due("FarBuildings.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Round", RuleLog.DetailSeconds, $"FarBuildings.Round: {Homes.Count} piece(s), " +
                                                                       $"{Cells.Count} block(s), works={works}");
        }
    }

    /// <summary>A piece goes away: its block shows single pieces at once.</summary>
    internal static void Gone(WearNTear piece)
    {
        bool known = Homes.TryGetValue(piece, out BuildingCell cell);
        if (known)
        {
            Homes.Remove(piece);
            if (cell.Has(piece))
            {
                StopBuilding(cell);
            }

            cell.Remove(piece, Time.time);
            SceneryUnits.Far.Counter.Because("a piece is gone");
        }

        if (RuleLog.Due("FarBuildings.Gone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Gone", RuleLog.DetailSeconds, $"FarBuildings.Gone: {piece.name}, " +
                                                                      $"known={known}");
        }
    }

    /// <summary>The player points at a piece with a tool: single pieces for a moment, so its colour is seen.</summary>
    internal static void Touched(WearNTear piece)
    {
        bool known = Homes.TryGetValue(piece, out BuildingCell cell);
        if (known)
        {
            cell.Touch(Time.time + CellRules.TouchSeconds);
        }

        if (RuleLog.Due("FarBuildings.Touched", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Touched", RuleLog.DetailSeconds, $"FarBuildings.Touched: {piece.name}, " +
                                                                         $"known={known}");
        }
    }

    /// <summary>A piece looks different now, new, worn or broken: its block is made again.</summary>
    internal static void Changed(WearNTear piece)
    {
        bool known = Homes.TryGetValue(piece, out BuildingCell cell);
        if (known && cell.Has(piece))
        {
            StopBuilding(cell);
            cell.Dissolve(Time.time);
            SceneryUnits.Far.Counter.Because("a piece looks different");
        }

        if (RuleLog.Due("FarBuildings.Changed", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Changed", RuleLog.DetailSeconds, $"FarBuildings.Changed: {piece.name}, " +
                                                                         $"known={known}");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarBuildings.Forget: {Cells.Count} block(s)");
        StopBuilding(_building);
        InTurn.ForEach(cell => cell.Dissolve(0d));
        Cells.Clear();
        Homes.Clear();
        InTurn.Clear();
        ReadableMeshes.Forget();
        ModelPoints.Forget();
        JoinWork.Forget();
        PieceParts.Forget();
        RecordBlocks.Forget();
        RecordParts.Forget();
        RecordKinds.Forget();
    }

    internal static string Text()
    {
        string text = $"{InTurn.Count(cell => cell.IsOne)} of {Cells.Count} blocks of buildings drawn as one, " +
                      $"{InTurn.Count(cell => cell.IsBuilt && cell.Detail == BlockDetail.Coarse)} for far away, " +
                      $"{InTurn.Sum(cell => cell.Bytes) / Megabyte} MB";
        ModLog.Verbose($"FarBuildings.Text: {text}");
        return text;
    }

    /// <summary>Why is this piece drawn alone?</summary>
    internal static string WhySingle(WearNTear piece)
    {
        return RuleLog.Decision("FarBuildings.WhySingle",
            Homes.TryGetValue(piece, out BuildingCell cell) ? cell.Why() : "not found yet");
    }

    private static void FindPieces(float now)
    {
        List<WearNTear> all = WearNTear.GetAllInstances();
        int turns = Finding.Turns(all.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _nextPiece = _nextPiece + 1 < all.Count ? _nextPiece + 1 : 0;
            WearNTear piece = all[_nextPiece];
            if (!Homes.ContainsKey(piece))
            {
                Vector3 place = piece.transform.position;
                (int, int, int) at = CellRules.CellOf(place.x, place.y, place.z);
                if (!Cells.TryGetValue(at, out BuildingCell cell))
                {
                    Cells[at] = cell = new BuildingCell(at);
                    InTurn.Add(cell);
                }

                // a chest or a lamp stays single whatever its block does
                if (!JoinEarly || PieceParts.FurnitureToo || PieceKinds.IsPlain(piece))
                {
                    StopBuilding(cell);
                    cell.Add(piece, now);
                    SceneryUnits.Far.Counter.Because("a new piece");
                }

                Homes[piece] = cell;
            }
        }

        if (RuleLog.Due("FarBuildings.FindPieces", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.FindPieces", RuleLog.DetailSeconds, $"FarBuildings.FindPieces: {all.Count} " +
                                                                            $"piece(s) in the world");
        }
    }

    private static void Look(BuildingCell cell, Vector3 eye, float now)
    {
        float metres = CellRules.Distance(cell.Place, eye.x, eye.y, eye.z);
        bool one = now >= cell.TouchedUntil && metres >= ToolReach &&
                   CellRules.IsOne(cell.Detail, cell.IsOne, metres);

        // before it is shown; after that see Compare
        bool same = !one || cell.IsOne || cell.IsSame();
        if (same)
        {
            cell.Show(one);
        }
        else
        {
            cell.Dissolve(now);
        }

        SceneryUnits.Far.Counter.Count(one && same);
        if (RuleLog.Due("FarBuildings.Look.Cell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Look.Cell", RuleLog.DetailSeconds, $"FarBuildings.Look: block {cell.Place}, " +
                                                                           $"one={one}, same={same}");
        }
    }

    // the one model when it still fits, but never the one for a far block in front of the player
    private static void Look(Vector3 eye, float now)
    {
        for (int i = 0; i < Math.Min(CellsPerFrame, InTurn.Count); i++)
        {
            _nextCell = _nextCell + 1 < InTurn.Count ? _nextCell + 1 : 0;
            BuildingCell cell = InTurn[_nextCell];
            if (cell.IsBuilt && cell != _building)
            {
                Look(cell, eye, now);
            }
        }

        if (RuleLog.Due("FarBuildings.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Look", RuleLog.DetailSeconds, $"FarBuildings.Look: at {now:0}s, block " +
                                                                      $"{_nextCell} of {InTurn.Count}");
        }
    }

    // some parts of one shown block in each frame, so a large block is no long frame
    private static void Compare(float now)
    {
        int parts = Comparing.Turns(Homes.Count, Time.unscaledDeltaTime);
        if (InTurn.Count > 0)
        {
            _compared %= InTurn.Count;
            BuildingCell cell = InTurn[_compared];
            Likeness likeness = cell.IsOne && cell != _building ? cell.Compare(parts) : Likeness.Same;
            _compared += likeness == Likeness.Open ? 0 : 1;
            if (likeness == Likeness.Different)
            {
                cell.Dissolve(now);
                SceneryUnits.Far.Counter.Because("the block was not like its pieces");
            }
        }

        if (RuleLog.Due("FarBuildings.Compare", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Compare", RuleLog.DetailSeconds, $"FarBuildings.Compare: block {_compared}, " +
                                                                         $"{parts} part(s)");
        }
    }

    private static void Begin(Vector3 eye, float tangent, float now)
    {
        (BuildingCell wanted, BlockDetail detail) = Next(eye, now);
        if (wanted != null && !HasRoom())
        {
            (wanted, detail) = MakeRoom(wanted, detail, eye, now);
        }

        _building = wanted;
        _steps = _building?.Build(detail, tangent);
        _searchAt = _building == null ? now + SearchSeconds : now;

        if (RuleLog.Due("FarBuildings.Begin", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Begin", RuleLog.DetailSeconds, $"FarBuildings.Begin: {wanted?.Place}, " +
                                                                       $"{detail}");
        }
    }

    private static void Build(Camera camera, float now)
    {
        float tangent = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector3 eye = camera.transform.position;

        // single pieces make every frame longer, so with late frames joining them comes first and not last
        double budget = JoinEarly
            ? SpareTime.Grant(WorkPriority.Medium, CellRules.JoinMs(SpareTime.UsualFrameMs), true)
            : SpareTime.Grant(WorkPriority.Low, BuildMs, false);
        Clock.Restart();
        if (_building == null && now >= _searchAt)
        {
            Begin(eye, tangent, now);
        }

        bool waits = false;
        while (_building != null && !waits && Clock.Elapsed.TotalMilliseconds < budget)
        {
            if (_steps.MoveNext())
            {
                waits = _steps.Current == BlockModel.Waits;
            }
            else
            {
                _building.Built(now);
                _building = null;
                _steps = null;
            }
        }

        SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        if (RuleLog.Due("FarBuildings.Build", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Build", RuleLog.DetailSeconds, $"FarBuildings.Build: budget {budget:0.0}ms, " +
                                                                       $"building={_building != null}");
        }
    }

    // the nearest block without a model, or with one that is too coarse for the distance
    private static (BuildingCell Cell, BlockDetail Detail) Next(Vector3 eye, float now)
    {
        (BuildingCell Cell, BlockDetail Detail) next = (null, BlockDetail.Coarse);
        float nearest = float.MaxValue;
        foreach (BuildingCell cell in InTurn)
        {
            float distance = CellRules.Distance(cell.Place, eye.x, eye.y, eye.z);
            bool wanted = !cell.IsBroken && distance < nearest &&
                          (!cell.IsBuilt || CellRules.NeedsFiner(cell.Detail, distance));
            if (wanted && CellRules.MayBuild(cell.Count, now - cell.ChangedAt, distance))
            {
                nearest = distance;
                next = (cell, CellRules.DetailFor(distance));
            }
        }

        if (RuleLog.Due("FarBuildings.Next", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.Next", RuleLog.DetailSeconds, $"FarBuildings.Next: {next.Cell?.Place}, " +
                                                                      $"{next.Detail}, at {nearest:0}m");
        }

        return next;
    }

    private static bool HasRoom()
    {
        return RuleLog.Decision("FarBuildings.HasRoom", InTurn.Sum(cell => cell.Bytes) < Most());
    }

    // when the memory is full, the farthest fine block is made of coarse models; when there is none, the farthest block
    // gives way to one near the player
    private static (BuildingCell Cell, BlockDetail Detail) MakeRoom(BuildingCell wanted, BlockDetail detail,
        Vector3 eye, float now)
    {
        var built = InTurn.Where(cell => cell.IsBuilt && cell != wanted)
            .OrderByDescending(cell => Metres(cell, eye)).ToList();
        BuildingCell fine = built.Find(cell => cell.Detail != BlockDetail.Coarse &&
                                               Metres(cell, eye) > CellRules.Coarse);
        (BuildingCell Cell, BlockDetail Detail) next = (fine, BlockDetail.Coarse);
        if (fine == null)
        {
            BuildingCell farthest = built.FirstOrDefault();
            if (farthest != null && CellRules.GivesWay(Metres(farthest, eye), Metres(wanted, eye)))
            {
                farthest.Dissolve(now);
            }

            next = (HasRoom() ? wanted : null, detail);
        }

        ModLog.Verbose($"FarBuildings.MakeRoom: for {wanted.Place}, {built.Count} built, next {next.Cell?.Place}, " +
                       $"{next.Detail}");
        return next;
    }

    private static float Metres(BuildingCell cell, Vector3 eye)
    {
        return RuleLog.Decision("FarBuildings.Metres", CellRules.Distance(cell.Place, eye.x, eye.y, eye.z));
    }

    // an eighth of the graphics card's memory, and never more than two gigabytes
    private static long Most()
    {
        long usual = Math.Min(MostMegabytes, SystemInfo.graphicsMemorySize / 8);
        long result = (TestMegabytes != 0 ? TestMegabytes : usual) * Megabyte;
        return RuleLog.Decision("FarBuildings.Most", result);
    }

    private static void StopBuilding(BuildingCell cell)
    {
        bool stops = cell != null && cell == _building;
        if (stops)
        {
            _building = null;
            _steps = null;
            cell.Dissolve(Time.time);
        }

        if (RuleLog.Due("FarBuildings.StopBuilding", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarBuildings.StopBuilding", RuleLog.DetailSeconds, $"FarBuildings.StopBuilding: returns " +
                                                                              $"{stops}");
        }
    }
}
