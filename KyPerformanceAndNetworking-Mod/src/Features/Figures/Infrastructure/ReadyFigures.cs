// ReadyFigures.cs - Far players and creatures are drawn from ready poses, many at once (CRW-03, CRW-12, CRW-13).

// kydl:read-only-observer - only the picture is another one; the creature lives, eats and is hit as in the game.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Figures.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>
///     Far players and creatures are drawn from ready poses, many at once (CRW-03, CRW-12, CRW-13). The engine bends
///     the skin of every figure in every frame. A pose is bent once and then shared by all figures that look the same.
///     Whoever fights, swims, sits or is near is drawn as in the game. The body itself stays, so hits count.
/// </summary>
internal static class ReadyFigures
{
    private const float LookSeconds = 0.5f;
    private const int MostModels = 3000;

    private static readonly AccessTools.FieldRef<Character, Animator> BodyOf =
        AccessTools.FieldRefAccess<Character, Animator>("m_animator");

    private static readonly Dictionary<long, PoseSet> Sets = new();
    private static readonly Dictionary<Character, Figure> Known = new();
    private static readonly CopyDraw Copies = new();
    private static float _next;

    internal static string Text => $"{Known.Values.Count(one => one.Drawn)} of {Known.Count} figure(s) from ready " +
                                   $"poses, {Sets.Count} look(s), {Sets.Values.Sum(one => one.Models)} model(s)";

    /// <summary>A figure has this look now; the poses are filled little by little.</summary>
    internal static event Action<GameObject, PoseSet, FigureLook> Dressed;

    /// <summary>Somebody else wants figures in the same picture.</summary>
    internal static event Action<CopyDraw> More;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _next)
        {
            _next = now + LookSeconds;
            Look(camera.transform.position);
        }

        bool room = Sets.Values.Sum(one => one.Models) < MostModels;
        bool taken = false;
        foreach (KeyValuePair<Character, Figure> one in Known.Where(one => one.Key != null))
        {
            taken = taken || (room && one.Value.Far && Take(one.Value));
            if (one.Value.Drawn)
            {
                Draw(one.Key, one.Value);
            }
        }

        More?.Invoke(Copies);
        int orders = Copies.Draw();
        ReadyFiguresFeature.Poses.Counter.Count(orders > 0);
        if (RuleLog.Due("ReadyFigures.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReadyFigures.Round", RuleLog.DetailSeconds, $"ReadyFigures.Round: {Text}, {orders} " +
                                                                       $"order(s)");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"ReadyFigures.Forget: {Text}");
        foreach (Figure figure in Known.Values)
        {
            Show(figure, false);
        }

        foreach (PoseSet set in Sets.Values)
        {
            set.Destroy();
        }

        Known.Clear();
        Sets.Clear();
        _next = 0f;
    }

    private static void Look(Vector3 eye)
    {
        Known.Keys.Where(one => one == null).ToList().ForEach(one => Known.Remove(one));
        foreach (Character one in Character.GetAllCharacters().Where(one => one != null && one != Player.m_localPlayer))
        {
            if (!Known.TryGetValue(one, out Figure figure))
            {
                Known[one] = figure = new Figure { Body = BodyOf(one), Root = one.transform };
            }

            figure.Gait = PoseRules.Of(Vector3.ProjectOnPlane(one.GetVelocity(), Vector3.up).magnitude);
            figure.Far = !IsBusy(one) && PoseRules.IsFar(figure.Drawn, Vector3.Distance(one.transform.position, eye));
            if (figure.Far)
            {
                Dress(figure);
            }

            Show(figure, figure.Far && figure.Set != null && figure.Set.IsWhole(figure.Gait));
        }

        RuleLog.Decision("ReadyFigures.Look", Known.Count);
    }

    // only standing, walking and running have ready poses
    private static bool IsBusy(Character one)
    {
        BaseAI mind = one.GetBaseAI();
        bool fights = one.InAttack() || one.IsStaggering() || one.IsDead() || (mind != null && mind.IsAlerted());
        bool other = one.IsAttached() || one.InWater() || one.IsFlying() || !one.IsOnGround();
        return RuleLog.Decision("ReadyFigures.IsBusy", fights || other);
    }

    // the same models with the same materials are the same look; clothes change, so it is asked again
    private static void Dress(Figure figure)
    {
        LODGroup steps = figure.Root.GetComponentInChildren<LODGroup>();
        IEnumerable<Renderer> all = steps != null
            ? steps.GetLODs().Last().renderers
            : figure.Root.GetComponentsInChildren<Renderer>(false);
        figure.Models = all.Where(one => one != null && one.enabled && one is SkinnedMeshRenderer or MeshRenderer)
            .ToList();
        long look = 17L;
        foreach (Renderer model in figure.Models)
        {
            look = look * 31L + (model is SkinnedMeshRenderer skin && skin.sharedMesh != null
                ? skin.sharedMesh.GetInstanceID()
                : model.name.GetHashCode());
            look = model.sharedMaterials.Where(one => one != null)
                .Aggregate(look, (sum, one) => sum * 31L + one.GetInstanceID());
        }

        if (!Sets.TryGetValue(look, out PoseSet set))
        {
            Sets[look] = set = new PoseSet();
        }

        if (figure.Set != set || figure.Look == null)
        {
            figure.Look = new FigureLook(figure.Models);
            Dressed?.Invoke(figure.Root.gameObject, set, figure.Look);
        }

        figure.Set = set;
        RuleLog.Decision("ReadyFigures.Dress", look);
    }

    // at most one pose is made in a frame, from a figure that the engine is moving
    private static bool Take(Figure figure)
    {
        bool takes = false;
        bool can = figure.Set != null && !figure.Drawn && figure.Body != null && figure.Body.isActiveAndEnabled &&
                   !figure.Body.IsInTransition(0) && figure.Models.Exists(one => one != null && one.isVisible);
        if (can)
        {
            AnimatorStateInfo now = figure.Body.GetCurrentAnimatorStateInfo(0);
            int pose = PoseRules.At(now.normalizedTime);
            takes = now.loop && !figure.Set.Has(figure.Gait, pose);
            if (takes)
            {
                figure.Set.Take(figure.Gait, pose, now.length, figure.Root, figure.Models);
            }
        }

        return RuleLog.Decision("ReadyFigures.Take", takes);
    }

    private static void Draw(Character one, Figure figure)
    {
        figure.Phase += Time.deltaTime / Mathf.Max(0.1f, figure.Set.Seconds(figure.Gait));
        PoseSet.Part[] parts = figure.Set.Of(figure.Gait, PoseRules.At(figure.Phase));
        Copies.Add(parts, figure.Look, one.transform.localToWorldMatrix);
        RuleLog.Decision("ReadyFigures.Draw", parts.Length);
    }

    // the renderers themselves stay switched on, so nobody else notices
    private static void Show(Figure figure, bool drawn)
    {
        if (drawn != figure.Drawn)
        {
            figure.Drawn = drawn;
            foreach (Renderer model in figure.Models.Where(one => one != null))
            {
                model.forceRenderingOff = drawn;
            }
        }

        RuleLog.Decision("ReadyFigures.Show", drawn);
    }

    private sealed class Figure
    {
        internal Animator Body;
        internal bool Drawn;
        internal bool Far;
        internal Gait Gait;
        internal FigureLook Look;
        internal List<Renderer> Models = new();
        internal double Phase;
        internal Transform Root;
        internal PoseSet Set;
    }
}
