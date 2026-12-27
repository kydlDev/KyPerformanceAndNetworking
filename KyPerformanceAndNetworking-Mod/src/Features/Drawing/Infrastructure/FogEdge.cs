// FogEdge.cs - What fog or a storm hides completely is not drawn (REN-37).

using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     What fog or a storm hides completely is not drawn (REN-37). Only buildings, trees, rocks and things that lie
///     around; ground, water, sky and creatures stay as they are.
/// </summary>
internal static class FogEdge
{
    private const float LookSeconds = 0.25f;
    private const int AllLayers = 32;

    private static readonly string[] Names =
    {
        "piece", "piece_nonsolid", "Default_small", "static_solid", "item"
    };

    private static readonly float[] Distances = new float[AllLayers];
    private static Camera _camera;
    private static int[] _layers;
    private static float _metres;
    private static float _nextLook;

    internal static void Round(float now)
    {
        if (now >= _nextLook)
        {
            _nextLook = now + LookSeconds;
            Camera camera = Utils.GetMainCamera();
            float metres = RenderSettings.fog
                ? FogReach.Metres(RenderSettings.fogDensity, RenderSettings.fogMode == FogMode.ExponentialSquared)
                : FogReach.All;
            if (camera != null && (camera != _camera || FogReach.IsWorthIt(_metres, metres)))
            {
                Tell(camera, metres);
            }

            DrawingFeature.BehindFog.Counter.Count(_metres > FogReach.All);
        }

        if (RuleLog.Due("FogEdge.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FogEdge.Round", RuleLog.DetailSeconds, $"FogEdge.Round: fog " +
                                                                  $"{RenderSettings.fogDensity:0.0000}, up to " +
                                                                  $"{_metres:0} m");
        }
    }

    /// <summary>The camera draws everything again.</summary>
    internal static void Forget()
    {
        ModLog.Verbose($"FogEdge.Forget: was at {_metres:0} m");
        if (_camera != null)
        {
            Tell(_camera, FogReach.All);
        }

        _camera = null;
        _nextLook = 0f;
    }

    private static void Tell(Camera camera, float metres)
    {
        _layers ??= Names.Select(LayerMask.NameToLayer).Where(layer => layer >= 0).ToArray();
        foreach (int layer in _layers)
        {
            Distances[layer] = metres;
        }

        camera.layerCullDistances = Distances;
        camera.layerCullSpherical = metres > FogReach.All;
        _camera = camera;
        _metres = metres;
        if (RuleLog.Due("FogEdge.Tell", RuleLog.DetailSeconds))
        {
            RuleLog.Every("FogEdge.Tell", RuleLog.DetailSeconds, $"FogEdge.Tell: {_layers.Length} layer(s) up to " +
                                                                 $"{metres:0} m");
        }
    }
}
