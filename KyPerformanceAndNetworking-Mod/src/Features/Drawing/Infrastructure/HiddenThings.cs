// HiddenThings.cs - Furniture, lamps and flames behind walls are not drawn (REN-05).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Furniture, lamps and flames behind walls are not drawn (REN-05). In a castle of 25,000 pieces the engine draws
///     5,400 of them one by one, and the player sees 200. Walls, floors and roofs themselves are always drawn. It does
///     not matter where the camera looks, only where it is, so turning around shows nothing new.
/// </summary>
internal static class HiddenThings
{
    // one round of looks takes this long while the camera moves, and longer while it stands still
    private const int PerFrame = 250;
    private const double LookSeconds = 0.25d;
    private const double CalmSeconds = 1d;
    private const double FindSeconds = 2d;
    private const int FindPerFrame = 300;

    // where the camera will be when all have been looked at
    private const float Ahead = 0.3f;
    private const float Fastest = 12f;

    private static readonly AccessTools.FieldRef<List<Piece>> All =
        AccessTools.StaticFieldRefAccess<List<Piece>>(AccessTools.Field(typeof(Piece), "s_allPieces"));

    private static readonly HashSet<int> Known = new();
    private static readonly List<HiddenThing> Things = new();
    private static readonly List<HiddenThing> InTurn = new();
    private static readonly TurnPace Finding = new(FindSeconds, FindPerFrame);
    private static readonly TurnPace Looking = new(LookSeconds, PerFrame);
    private static readonly TurnPace LookingCalmly = new(CalmSeconds, PerFrame);
    private static Vector3 _eyeBefore;
    private static Vector3 _standsAt;
    private static float _standsSince;
    private static int _nextPiece;
    private static int _next;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && !SpareTimeIsLoading())
        {
            Vector3 eye = camera.transform.position;
            Vector3 speed = Vector3.ClampMagnitude((eye - _eyeBefore) / Mathf.Max(Time.unscaledDeltaTime, 0.001f),
                Fastest);
            _eyeBefore = eye;
            if (HiddenRules.HasMoved((eye - _standsAt).magnitude))
            {
                _standsAt = eye;
                _standsSince = now;
            }

            Find();
            Look(eye, eye + speed * Ahead, HiddenRules.IsCalm(now - _standsSince) ? LookingCalmly : Looking);
        }

        if (RuleLog.Due("HiddenThings.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Round", RuleLog.DetailSeconds, $"HiddenThings.Round: at {now:0}s, " +
                $"{Things.Count} thing(s), {Things.Count(one => one.IsHidden)} behind walls");
        }
    }

    /// <summary>Everything is drawn again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"HiddenThings.Forget: {Things.Count} thing(s)");
        Things.ForEach(one => one.Show());
        Things.Clear();
        Known.Clear();
        WallLooks.Forget();
        _next = 0;
        _nextPiece = 0;
    }

    private static bool SpareTimeIsLoading()
    {
        return RuleLog.Decision("HiddenThings.SpareTimeIsLoading", Foundation.Infrastructure.SpareTime.Loading);
    }

    private static void Find()
    {
        List<Piece> all = All();
        int turns = Finding.Turns(all.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns; i++)
        {
            _nextPiece = _nextPiece + 1 < all.Count ? _nextPiece + 1 : 0;
            Piece piece = all[_nextPiece];

            // walls and floors belong to the blocks; ships and carts move
            if (!Known.Contains(piece.GetInstanceID()) && piece.TryGetComponent(out ZNetView view) && view.IsValid())
            {
                Known.Add(piece.GetInstanceID());
                if (piece.TryGetComponent(out WearNTear wear) && !PieceParts.IsPlain(wear) &&
                    piece.GetComponentInParent<Rigidbody>() == null)
                {
                    Things.Add(new HiddenThing(piece));
                }
            }
        }

        if (RuleLog.Due("HiddenThings.Find", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Find", RuleLog.DetailSeconds, $"HiddenThings.Find: {turns} of {all.Count}, " +
                                                                      $"{Things.Count} thing(s)");
        }
    }

    private static void Look(Vector3 eye, Vector3 soon, TurnPace pace)
    {
        InTurn.Clear();
        int turns = pace.Turns(Things.Count, Time.unscaledDeltaTime);
        for (int i = 0; i < turns && Things.Count > 0; i++)
        {
            _next = _next < Things.Count ? _next : 0;
            HiddenThing one = Things[_next];
            if (!one.IsThere)
            {
                // the last one takes its place
                Things[_next] = Things[Things.Count - 1];
                Things.RemoveAt(Things.Count - 1);
            }
            else
            {
                _next++;
                if (one.Measure())
                {
                    InTurn.Add(one);
                }
            }
        }

        WallLooks.Ask(InTurn, eye, soon);
        DrawingFeature.BehindWalls.Counter.Count(InTurn.Exists(one => one.IsHidden));
        if (RuleLog.Due("HiddenThings.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("HiddenThings.Look", RuleLog.DetailSeconds, $"HiddenThings.Look: {InTurn.Count} in turn");
        }
    }
}
