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
    private const float ShortestSeconds = 0.1f;
    private const long Prime = 31L;

    private static readonly AccessTools.FieldRef<Character, Animator> BodyOf =
        AccessTools.FieldRefAccess<Character, Animator>("m_animator");

    private static readonly Dictionary<long, PoseSet> Sets = new();
    private static readonly Dictionary<Character, Figure> Known = new();
    private static readonly CopyDraw Copies = new();
    private static float _next;

    internal static string Text => $"{Known.Values.Count(one => one.Drawn)} of {Known.Count} figure(s) from ready " +
                                   $"poses, {Sets.Count} look(s), {Sets.Values.Sum(one => one.Models)} model(s)";

    /// <summary>A figure has this look now; the poses are filled little by little.</summary>
    internal static Action<GameObject, PoseSet, FigureLook> Dressed { get; set; }

    /// <summary>Somebody else wants figures in the same picture.</summary>
    internal static Action<CopyDraw> More { get; set; }

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _next)
        {
            _next = now + LookSeconds;
            Look(camera.transform.position);
        }

        ShowAll();
        More?.Invoke(Copies);
        int orders = Copies.Draw();
        ReadyFiguresFeature.Poses.Counter.Count(orders > 0);
        if (RuleLog.Due("ReadyFigures.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReadyFigures.Round", RuleLog.DetailSeconds, $"ReadyFigures.Round: {Text}, {orders} " +
                                                                       $"order(s)");
        }
    }

    private static void ShowAll()
    {
        bool room = Sets.Values.Sum(one => one.Models) < MostModels;
        foreach (KeyValuePair<Character, Figure> one in Known.Where(one => one.Key != null))
        {
            if (FightPoses.IsOn && one.Value.Far)
            {
                Watch(one.Key, one.Value);
            }

            room = room && !(one.Value.Far && Take(one.Value));
            if (one.Value.Drawn)
            {
                Draw(one.Key, one.Value);
            }
        }

        RuleLog.Decision("ReadyFigures.ShowAll", room);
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

            figure.Fight = 0;
            figure.Gait = PoseRules.Of(Vector3.ProjectOnPlane(one.GetVelocity(), Vector3.up).magnitude);
            figure.Far = !IsBusy(one) && PoseRules.IsFar(figure.Drawn, Vector3.Distance(one.transform.position, eye));
            if (figure.Far)
            {
                Dress(figure);
            }

            Show(figure, figure.Far && figure.Set != null && figure.Set.IsWhole(figure.Motion));
        }

        RuleLog.Decision("ReadyFigures.Look", Known.Count);
    }

    // only standing, walking and running have ready poses
    private static bool IsBusy(Character one)
    {
        BaseAI mind = one.GetBaseAI();
        bool alert = mind != null && mind.IsAlerted();
        bool fights = alert || one.InAttack() || one.IsStaggering() || one.IsDead();
        bool other = one.IsAttached() || one.InWater() || one.IsFlying() || !one.IsOnGround();
        return RuleLog.Decision("ReadyFigures.IsBusy", (fights && !FightPoses.IsOn) || other);
    }

    // a blow is shorter than the time between two looks, so it is asked in every frame
    private static void Watch(Character one, Figure figure)
    {
        figure.Fight = FightPoses.StateOf(one, figure.Body);
        Show(figure, figure.Set != null && figure.Set.IsWhole(figure.Motion));
        FightPosesFeature.Fights.Counter.Count(figure.Drawn && figure.Fight != 0);
        RuleLog.Decision("ReadyFigures.Watch", figure.Fight);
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
        long look = figure.Models.Aggregate(Prime, (sum, one) => sum * Prime + NumberOf(one));
        if (!Sets.TryGetValue(look, out PoseSet set))
        {
            Sets[look] = set = new PoseSet();
        }

        if (figure.Set != set || figure.Picture == null)
        {
            figure.Picture = new FigureLook(figure.Models);
            Dressed?.Invoke(figure.Root.gameObject, set, figure.Picture);
        }

        figure.Set = set;
        RuleLog.Decision("ReadyFigures.Dress", look);
    }

    private static long NumberOf(Renderer model)
    {
        long number = model is SkinnedMeshRenderer skin && skin.sharedMesh != null
            ? skin.sharedMesh.GetInstanceID()
            : model.name.GetHashCode();
        return RuleLog.Decision("ReadyFigures.NumberOf", model.sharedMaterials.Where(one => one != null)
            .Aggregate(number, (sum, one) => sum * Prime + one.GetInstanceID()));
    }

    private static bool CanTake(Figure figure)
    {
        bool moves = figure.Body != null && figure.Body.isActiveAndEnabled && !figure.Body.IsInTransition(0);
        bool wanted = moves && figure.Set != null && !figure.Drawn;
        return RuleLog.Decision("ReadyFigures.CanTake",
            wanted && figure.Models.Exists(one => one != null && one.isVisible));
    }

    // at most one pose is made in a frame, from a figure that the engine is moving
    private static bool Take(Figure figure)
    {
        bool takes = false;
        if (CanTake(figure))
        {
            AnimatorStateInfo now = figure.Body.GetCurrentAnimatorStateInfo(0);
            bool fights = figure.Fight != 0;
            int pose = fights ? PoseRules.Once(now.normalizedTime) : PoseRules.At(now.normalizedTime);
            takes = (now.loop || fights) && !figure.Set.Has(figure.Motion, pose);
            if (takes)
            {
                figure.Set.Take(figure.Motion, pose, now.length, figure.Root, figure.Models);
            }
        }

        return RuleLog.Decision("ReadyFigures.Take", takes);
    }

    private static void Draw(Character one, Figure figure)
    {
        figure.Phase += Time.deltaTime / Mathf.Max(ShortestSeconds, figure.Set.Seconds(figure.Motion));
        int pose = figure.Fight == 0
            ? PoseRules.At(figure.Phase)
            : PoseRules.Once(figure.Body.GetCurrentAnimatorStateInfo(0).normalizedTime);
        PoseSet.Part[] parts = figure.Set.Of(figure.Motion, pose);
        Copies.Add(parts, figure.Picture, one.transform.localToWorldMatrix);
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
        internal int Fight;
        internal Gait Gait;
        internal List<Renderer> Models = new();
        internal double Phase;
        internal FigureLook Picture;
        internal Transform Root;
        internal PoseSet Set;

        internal int Motion => PoseRules.Motion(Gait, Fight);
    }
}
