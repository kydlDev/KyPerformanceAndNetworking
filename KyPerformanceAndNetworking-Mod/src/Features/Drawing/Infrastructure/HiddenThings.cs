// HiddenThings.cs - Furniture, lamps and flames behind walls are not drawn (REN-05).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Furniture, lamps and flames behind walls are not drawn (REN-05). In a castle of 25,000 pieces the engine draws
///     them one by one, and most are behind walls. Walls, floors and roofs themselves are always drawn. It does not
///     matter where the camera looks, only where it is, so turning around shows nothing new.
/// </summary>
internal static class HiddenThings
{
    private const double FindSeconds = 2d;
    private const int FindPerFrame = 300;
    private const double MeasureSeconds = 5d;
    private const int MeasurePerFrame = 40;

    // from the begin of one search to the next: while the camera moves, and while it stands still
    private const float SearchSeconds = 0.1f;
    private const float CalmSeconds = 1f;

    // for the answers in one frame: a border of a large base brings thousands at once
    private const double NewsSeconds = 0.002d;

    // where the camera will be when the next search is over
    private const float Ahead = 0.3f;
    private const float Fastest = 12f;

    private static readonly AccessTools.FieldRef<List<Piece>> All =
        AccessTools.StaticFieldRefAccess<List<Piece>>(AccessTools.Field(typeof(Piece), "s_allPieces"));

    private static readonly HashSet<int> Known = new();
    private static readonly List<HiddenThing> Things = new();
    private static readonly List<HiddenThing> ByNumber = new();

    // the search has no lock: what changes meanwhile waits until it is idle
    private static readonly List<HiddenThing> Measured = new();
    private static readonly List<HiddenThing> Gone = new();
    private static readonly List<(int Piece, WallBox Box)> NewWalls = new();
    private static readonly List<int> GoneWalls = new();
    private static readonly TurnPace Finding = new(FindSeconds, FindPerFrame);
    private static readonly TurnPace Measuring = new(MeasureSeconds, MeasurePerFrame);
    private static WallWatch _watch;
    private static Vector3 _eyeBefore;
    private static Vector3 _standsAt;
    private static float _standsSince;
    private static float _searchAt;
    private static int _nextPiece;
    private static int _next;
    private static int _told;

    private static void Search(Vector3 eye, float now)
    {
        var speed = Vector3.ClampMagnitude((eye - _eyeBefore) / Mathf.Max(Time.unscaledDeltaTime, 0.001f), Fastest);
        _eyeBefore = eye;
        if (HiddenRules.HasMoved((eye - _standsAt).magnitude))
        {
            _standsAt = eye;
            _standsSince = now;
        }

        Find();
        MeasureSome();
        bool begins = _watch.IsIdle && now >= _searchAt && TakeNews();
        if (begins)
        {
            bool calm = HiddenRules.IsCalm(now - _standsSince);
            float rest = (float)(_watch.TookSeconds * HiddenRules.Rest(SystemInfo.processorCount));
            _searchAt = now + Mathf.Max(calm ? CalmSeconds : SearchSeconds, rest);
            _watch.Begin(WallBoxes.Of(eye), WallBoxes.Of(eye + speed * Ahead));
        }

        if (RuleLog.Due("HiddenThings.Search", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Search", RuleLog.DetailSeconds, $"HiddenThings.Search: at {now:0}s, " +
                                                                        $"begins={begins}");
        }
    }

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        _watch ??= new WallWatch();
        if (camera != null && !SpareTime.Loading && !_watch.HasFailed)
        {
            Search(camera.transform.position, now);
        }

        if (_watch.HasFailed && Things.Count > 0)
        {
            Forget();
        }

        if (RuleLog.Due("HiddenThings.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Round", RuleLog.DetailSeconds, $"HiddenThings.Round: at {now:0}s, " +
                                                                       $"{Things.Count} thing(s), " +
                                                                       $"{Things.Count(one => one.IsHidden)} behind " +
                                                                       $"{_watch?.Walls.Pieces} wall(s)");
        }
    }

    /// <summary>A piece of a building is gone: one may look through there now.</summary>
    internal static void WallGone(WearNTear piece)
    {
        int id = piece.GetInstanceID();
        NewWalls.RemoveAll(wall => wall.Piece == id);
        GoneWalls.Add(id);
        Known.Remove(id);
        _searchAt = 0f;
        if (RuleLog.Due("HiddenThings.WallGone", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.WallGone", RuleLog.DetailSeconds, $"HiddenThings.WallGone: {piece.name}");
        }
    }

    /// <summary>Everything is drawn again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"HiddenThings.Forget: {Things.Count} thing(s)");
        bool failed = _watch != null && _watch.HasFailed;
        Things.Where(one => one.IsHidden).ToList().ForEach(one => one.Show());
        Things.Clear();
        ByNumber.Clear();
        Known.Clear();
        Measured.Clear();
        Gone.Clear();
        NewWalls.Clear();
        GoneWalls.Clear();
        _watch?.End();

        // after a fault it stays, so nothing begins again
        _watch = failed ? _watch : null;
        _next = 0;
        _told = 0;
        _nextPiece = 0;
        _searchAt = 0f;
    }

    private static void Find()
    {
        List<Piece> all = All();
        int turns = Finding.Turns(all.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _nextPiece = _nextPiece + 1 < all.Count ? _nextPiece + 1 : 0;
            if (all[_nextPiece].TryGetComponent(out WearNTear wear) && !Known.Contains(wear.GetInstanceID()))
            {
                Meet(all[_nextPiece], wear);
            }
        }

        if (RuleLog.Due("HiddenThings.Find", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Find", RuleLog.DetailSeconds, $"HiddenThings.Find: {turns} of {all.Count}, " +
                                                                      $"{Things.Count} thing(s)");
        }
    }

    // a wall hides other things; furniture can be hidden; ships and carts move and are left alone
    private static void Meet(Piece piece, WearNTear wear)
    {
        int id = wear.GetInstanceID();
        bool real = piece.TryGetComponent(out ZNetView view) && view.IsValid();
        bool plain = real && PieceKinds.IsPlain(wear);
        if (plain)
        {
            WallBoxes.Of(wear).ForEach(box => NewWalls.Add((id, box)));
        }
        else if (real && piece.GetComponentInParent<Rigidbody>() == null)
        {
            Things.Add(new HiddenThing(piece) { Place = Things.Count });
        }
        else
        {
            // the piece in the player's hand
        }

        if (real)
        {
            Known.Add(id);
        }

        if (RuleLog.Due("HiddenThings.Meet", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Meet", RuleLog.DetailSeconds, $"HiddenThings.Meet: {piece.name}, " +
                                                                      $"real={real}, plain={plain}");
        }
    }

    private static void MeasureSome()
    {
        int turns = Measuring.Turns(Things.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _next = _next + 1 < Things.Count ? _next + 1 : 0;
            HiddenThing one = Things[_next];
            if (!one.IsThere)
            {
                Gone.Add(one);
            }
            else if (one.Measure())
            {
                Measured.Add(one);
            }
            else
            {
                // nothing of it is drawn, so there is nothing to gain
            }
        }

        if (RuleLog.Due("HiddenThings.MeasureSome", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.MeasureSome", RuleLog.DetailSeconds, $"HiddenThings.MeasureSome: {turns}, " +
                                                                             $"{Gone.Count} gone");
        }
    }

    // while the search is idle, some in each frame: first its answers, because after that the numbers may change
    private static bool TakeNews()
    {
        long end = Stopwatch.GetTimestamp() + (long)(NewsSeconds * Stopwatch.Frequency);
        for (; _told < _watch.News.Count && Stopwatch.GetTimestamp() < end; _told++)
        {
            (int thing, bool hidden, float metres) = _watch.News[_told];
            if (ByNumber[thing].IsThere)
            {
                ByNumber[thing].Set(hidden, metres);
            }
        }

        bool done = _told >= _watch.News.Count && IsDone(GoneWalls, piece => _watch.Walls.Remove(piece), end) &&
                    IsDone(NewWalls, wall => _watch.Walls.Add(wall.Piece, wall.Box), end);
        done = done && IsDone(Measured, Place, end) && IsDone(Gone, TakeOut, end);
        if (done)
        {
            SceneryUnits.BehindWalls.Counter.Count(_watch.News.Count > 0);
            _told = 0;
        }

        if (RuleLog.Due("HiddenThings.TakeNews", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.TakeNews", RuleLog.DetailSeconds, $"HiddenThings.TakeNews: " +
                                                                          $"{_watch.News.Count} changed, " +
                                                                          $"{NewWalls.Count} new wall(s) and " +
                                                                          $"{Gone.Count} thing(s) wait, done={done}");
        }

        return done;
    }

    // from the end of the list, until it is empty or the time is over
    private static bool IsDone<T>(List<T> waiting, Action<T> each, long end)
    {
        while (waiting.Count > 0 && Stopwatch.GetTimestamp() < end)
        {
            T one = waiting[waiting.Count - 1];
            waiting.RemoveAt(waiting.Count - 1);
            each(one);
        }

        return RuleLog.Decision("HiddenThings.IsDone", waiting.Count == 0);
    }

    private static void Place(HiddenThing one)
    {
        var box = new ThingBox(WallBoxes.Of(one.Box.center), WallBoxes.Of(one.Box.extents));
        if (one.Number < 0)
        {
            one.Number = _watch.Add(box);
            ByNumber.Add(one);
        }
        else
        {
            _watch.Move(one.Number, box);
        }

        if (RuleLog.Due("HiddenThings.Place", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Place", RuleLog.DetailSeconds, $"HiddenThings.Place: number {one.Number}");
        }
    }

    // the last one gets its number and its place
    private static void TakeOut(HiddenThing one)
    {
        if (one.Place >= 0)
        {
            HiddenThing end = Things[Things.Count - 1];
            Things[one.Place] = end;
            end.Place = one.Place;
            Things.RemoveAt(Things.Count - 1);
            one.Place = -1;
            one.Leave();
        }

        if (one.Number >= 0)
        {
            _watch.Remove(one.Number);
            HiddenThing last = ByNumber[ByNumber.Count - 1];
            ByNumber[one.Number] = last;
            last.Number = one.Number;
            ByNumber.RemoveAt(ByNumber.Count - 1);
            one.Number = -1;
        }

        if (RuleLog.Due("HiddenThings.TakeOut", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.TakeOut", RuleLog.DetailSeconds, $"HiddenThings.TakeOut: number " +
                                                                         $"{one.Number}, {ByNumber.Count} left");
        }
    }
}
