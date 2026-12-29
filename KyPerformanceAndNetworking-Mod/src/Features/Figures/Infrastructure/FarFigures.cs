// FarFigures.cs - Animates far figures of a crowd less often (CRW-01, CRW-02).

// kydl:read-only-observer - it only decides how often the picture of a creature moves; the game moves the creature.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     Animates far figures of a crowd less often (CRW-01, CRW-02). The engine animates every figure in every step, and
///     with slow frames several times for one picture. Here a far figure gets one step of the whole time that passed,
///     so it walks as fast as before. Whoever fights is always animated as in the game.
/// </summary>
internal static class FarFigures
{
    private const float RankSeconds = 0.5f;

    private static readonly AccessTools.FieldRef<Character, Animator> BodyOf =
        AccessTools.FieldRefAccess<Character, Animator>("m_animator");

    private static readonly Dictionary<Character, Figure> Known = new();
    private static float _nextRanks;

    /// <summary>How many figures are not animated by the engine now.</summary>
    internal static int Slowed => Known.Values.Count(figure => figure.Pace != Pace.Full);

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _nextRanks)
        {
            _nextRanks = now + RankSeconds;
            Rank(camera.transform.position);
        }

        int steps = 0;
        foreach (KeyValuePair<Character, Figure> one in Known)
        {
            steps += one.Value.Pace != Pace.Full && Step(one.Key, one.Value) ? 1 : 0;
        }

        FiguresFeature.Far.Counter.Count(steps < Known.Count);
        if (RuleLog.Due("FarFigures.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarFigures.Round", RuleLog.DetailSeconds,
                $"FarFigures.Round: {Known.Count} figure(s), {Slowed} by us, {steps} step(s) now");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"FarFigures.Forget: {Slowed} go back to the engine");
        foreach (Figure figure in Known.Values)
        {
            Change(figure, Pace.Full, 0);
        }

        Known.Clear();
        _nextRanks = 0f;
    }

    private static void Rank(Vector3 eye)
    {
        foreach (Character gone in Known.Keys.Where(one => one == null).ToList())
        {
            Known.Remove(gone);
        }

        int rank = 0;
        foreach ((Character one, float distance) in Character.GetAllCharacters()
                     .Where(one => one != null && one != Player.m_localPlayer)
                     .Select(one => (one, Vector3.Distance(one.transform.position, eye))).OrderBy(one => one.Item2))
        {
            if (!Known.TryGetValue(one, out Figure figure))
            {
                Animator body = BodyOf(one);
                figure = new Figure { Body = body, Skins = one.GetComponentsInChildren<SkinnedMeshRenderer>() };
                Known[one] = figure;
            }

            Pace pace = AnimationPace.Of(figure.Pace, rank, distance);
            Change(figure, MustBeFull(one, figure) ? Pace.Full : pace, rank);
            rank++;
        }

        if (RuleLog.Due("FarFigures.Rank", RuleLog.DetailSeconds))
        {
            Animator first = Known.Values.Select(figure => figure.Body).FirstOrDefault(body => body != null);
            RuleLog.Every("FarFigures.Rank", RuleLog.DetailSeconds, $"FarFigures.Rank: {rank} figure(s), the first " +
                                                                    $"is animated {first?.updateMode}");
        }
    }

    private static bool IsPaused(Figure figure)
    {
        bool paused = figure.Body != null && figure.Body.isActiveAndEnabled is false &&
                      figure.Body.gameObject.activeInHierarchy;
        return RuleLog.Decision("FarFigures.IsPaused", paused);
    }

    // returns whether it moved
    private static bool Step(Character one, Figure figure)
    {
        figure.Waited += Time.deltaTime;
        bool due = one != null && IsPaused(figure) && AnimationPace.Due(figure.Pace, figure.Waited);
        if (one != null && (IsAwake(one) || (due && MustBeFull(one, figure))))
        {
            Change(figure, Pace.Full, 0);
            due = false;
        }

        if (due)
        {
            figure.Body.Update(figure.Waited);
            figure.Waited = 0f;
        }

        if (RuleLog.Due("FarFigures.Step", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarFigures.Step", RuleLog.DetailSeconds, $"FarFigures.Step: {figure.Pace}, moves={due}");
        }

        return due;
    }

    // asked in every frame: a creature that is about to strike has noticed somebody first, a player has not
    private static bool IsAwake(Character one)
    {
        BaseAI mind = one.GetBaseAI();
        return RuleLog.Decision("FarFigures.IsAwake", mind != null ? mind.IsAlerted() : one.InAttack());
    }

    private static bool Fights(Character one)
    {
        BaseAI mind = one.GetBaseAI();
        bool fights = one.IsBoss() || one.InAttack() || one.IsStaggering() || one.IsDead();
        fights = fights || one.IsAttached() || (mind != null && mind.IsAlerted());
        return RuleLog.Decision("FarFigures.Fights", fights);
    }

    // blows are timed by the animation, and the engine itself leaves out figures behind the camera
    private static bool MustBeFull(Character one, Figure figure)
    {
        bool left = figure.Body == null || (figure.Body.cullingMode != AnimatorCullingMode.AlwaysAnimate &&
                                            !figure.Skins.Any(skin => skin != null && skin.isVisible));
        return RuleLog.Decision("FarFigures.MustBeFull", left || Fights(one));
    }

    private static void Change(Figure figure, Pace pace, int rank)
    {
        if (pace != figure.Pace && figure.Body != null)
        {
            bool wasFull = figure.Pace == Pace.Full;
            if (wasFull && figure.Body.enabled)
            {
                figure.Body.enabled = false;
                figure.IsOurs = true;
                figure.Waited = AnimationPace.Start(rank);
            }
            else if (pace == Pace.Full && figure.IsOurs)
            {
                figure.Body.enabled = true;
                figure.IsOurs = false;
            }
            else
            {
                // from one slow pace to the other, or somebody else has switched it off
            }

            // a figure that somebody else keeps still is not ours to move
            figure.Pace = figure.IsOurs ? pace : Pace.Full;
        }

        if (RuleLog.Due("FarFigures.Change", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FarFigures.Change", RuleLog.DetailSeconds, $"FarFigures.Change: rank {rank}, {figure.Pace}");
        }
    }

    private sealed class Figure
    {
        internal Animator Body;
        internal bool IsOurs;
        internal Pace Pace;
        internal SkinnedMeshRenderer[] Skins;
        internal float Waited;
    }
}
