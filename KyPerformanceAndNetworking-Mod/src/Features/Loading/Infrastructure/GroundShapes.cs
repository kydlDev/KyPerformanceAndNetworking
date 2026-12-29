// GroundShapes.cs - Ground is only built again when its heights changed, and drawn anew by time (STR-09, STR-11).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Loading.Infrastructure;

/// <summary>
///     Ground is only built again when its heights changed (STR-09). What you walk on is always built at once. What is
///     drawn of far ground, which stood there before, is made over several frames, the nearest first (STR-11); until
///     then the old picture stays. A server without a screen draws nothing.
/// </summary>
internal static class GroundShapes
{
    // so near to the edge of the ground you see every change at once
    private const float NearMeters = 32f;
    private const float LongestWait = 1f;
    private const double FrameMs = 3d;

    // so many more than after the last time, then those that are gone leave the list
    private const int CleanAfter = 100;

    private static readonly Action<Heightmap> Draw =
        AccessTools.MethodDelegate<Action<Heightmap>>(AccessTools.Method(typeof(Heightmap), "RebuildRenderMesh"));

    private static readonly Dictionary<Heightmap, float> Waiting = new();
    private static readonly Stopwatch Clock = new();

    private static readonly Dictionary<Heightmap, BuiltShape> Known = new();
    private static int _cleanAt = CleanAfter;
    private static bool _drawing;

    private static bool NoScreen { get; } = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

    /// <summary>Must the shape for walking be built? Not when the same one is there already.</summary>
    internal static bool MustShape(Heightmap ground, List<float> heights, Mesh mesh)
    {
        Vector3 place = ground.transform.position;
        BuiltShape shape = ShapeOf(ground);
        bool must = mesh == null || mesh.vertexCount != heights.Count ||
                    !shape.Matches(heights, place.x, place.y, place.z);
        if (must)
        {
            shape.Remember(heights, place.x, place.y, place.z);
        }

        LoadingFeature.Shapes.Counter.Count(must);
        if (RuleLog.Due("GroundShapes.MustShape", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapes.MustShape", RuleLog.DetailSeconds, $"GroundShapes.MustShape: ground at " +
                                                                           $"{place}, returns {must}");
        }

        return must;
    }

    private static bool HasPoints(Mesh picture)
    {
        return RuleLog.Decision("GroundShapes.HasPoints", picture != null && picture.vertexCount > 0);
    }

    private static bool MayWait(Heightmap ground)
    {
        bool may = !_drawing && !ground.IsDistantLod && !SpareTime.Loading && IsFar(ground);
        return RuleLog.Decision("GroundShapes.MayWait", may);
    }

    /// <summary>Must the picture of the ground be made now?</summary>
    internal static bool MustDraw(Heightmap ground, Mesh picture)
    {
        BuiltShape shape = ShapeOf(ground);
        bool old = HasPoints(picture);
        bool done = NoScreen || (shape.Drawn && old);
        bool later = !done && old && MayWait(ground);
        if (later && !Waiting.ContainsKey(ground))
        {
            Waiting[ground] = Time.time;
        }

        bool must = !done && !later;
        if (must)
        {
            shape.Drawn = true;
            Waiting.Remove(ground);
        }

        if (RuleLog.Due("GroundShapes.MustDraw", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapes.MustDraw", RuleLog.DetailSeconds, $"GroundShapes.MustDraw: done={done}, " +
                                                                          $"later={later}, returns {must}");
        }

        return must;
    }

    internal static void Round(float now)
    {
        if (Waiting.Count > 0)
        {
            bool overdue = Waiting.Values.Min() + LongestWait < now;
            double budget = SpareTime.Grant(WorkPriority.Medium, FrameMs, overdue);
            Clock.Restart();
            while (Waiting.Count > 0 && Clock.Elapsed.TotalMilliseconds < budget)
            {
                DrawNearest();
            }

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
        }

        if (RuleLog.Due("GroundShapes.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapes.Round", RuleLog.DetailSeconds, $"GroundShapes.Round: {Waiting.Count} wait");
        }
    }

    /// <summary>Switched off or the world ends: nothing stays old.</summary>
    internal static void Finish()
    {
        ModLog.Verbose($"GroundShapes.Finish: {Waiting.Count} wait");

        // while this is off the game builds ground that is not noted here
        Known.Clear();
        _cleanAt = CleanAfter;
        while (Waiting.Count > 0)
        {
            DrawNearest();
        }
    }

    private static BuiltShape ShapeOf(Heightmap ground)
    {
        if (!Known.TryGetValue(ground, out BuiltShape shape))
        {
            if (Known.Count >= _cleanAt)
            {
                Known.Keys.Where(one => one == null).ToList().ForEach(gone => Known.Remove(gone));
                _cleanAt = Known.Count + CleanAfter;
            }

            shape = new BuiltShape();
            Known[ground] = shape;
        }

        if (RuleLog.Due("GroundShapes.ShapeOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapes.ShapeOf", RuleLog.DetailSeconds, $"GroundShapes.ShapeOf: {Known.Count} known");
        }

        return shape;
    }

    private static void DrawNearest()
    {
        Heightmap nearest = Waiting.Keys.OrderBy(Distance).First();
        Waiting.Remove(nearest);
        if (nearest != null)
        {
            _drawing = true;
            try
            {
                Draw(nearest);
            }
            finally
            {
                _drawing = false;
            }
        }

        if (RuleLog.Due("GroundShapes.DrawNearest", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapes.DrawNearest", RuleLog.DetailSeconds, $"GroundShapes.DrawNearest: still " +
                                                                             $"there={nearest != null}, " +
                                                                             $"{Waiting.Count} wait");
        }
    }

    private static bool IsFar(Heightmap ground)
    {
        bool result = Distance(ground) > ground.m_width * ground.m_scale / 2f + NearMeters;
        return RuleLog.Decision("GroundShapes.IsFar", result);
    }

    // ground that is gone comes first and is only forgotten; the longer side counts, because ground is square
    private static float Distance(Heightmap ground)
    {
        Camera camera = Utils.GetMainCamera();
        float distance = 0f;
        if (ground != null && camera != null)
        {
            Vector3 way = ground.transform.position - camera.transform.position;
            distance = Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.z));
        }

        if (RuleLog.Due("GroundShapes.Distance", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GroundShapes.Distance", RuleLog.DetailSeconds, $"GroundShapes.Distance: returns " +
                                                                          $"{distance:0}m");
        }

        return distance;
    }
}
