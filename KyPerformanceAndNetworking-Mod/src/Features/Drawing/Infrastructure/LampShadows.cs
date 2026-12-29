// LampShadows.cs - Only the nearest lamps throw shadows of small things (REN-39, way C).

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Only the nearest lamps throw shadows of small things (REN-39, way C). Every lamp with shadows draws all around
///     it again. Beyond the third nearest lamp the layers of small things are left out; walls, players and creatures
///     stay.
/// </summary>
internal static class LampShadows
{
    private const float LookSeconds = 0.5f;
    private const int Nearest = 3;
    private const int Layers = 32;
    private const float Never = 0.01f;
    private static readonly string[] Small = { "piece_nonsolid", "item", "Default_small", "effect" };
    private static readonly Dictionary<Light, float[]> Ours = new();
    private static float[] _few;
    private static float _next;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        if (camera != null && now >= _next)
        {
            _next = now + LookSeconds;
            Look(camera.transform.position);
        }

        LampShadowsFeature.Lamps.Counter.Count(Ours.Count > 0);
        if (RuleLog.Due("LampShadows.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LampShadows.Round", RuleLog.DetailSeconds,
                $"LampShadows.Round: {Ours.Count} lamp(s) without small shadows");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LampShadows.Forget: {Ours.Count} lamp(s) as in the game");
        Ours.Keys.ToList().ForEach(GiveBack);
        Ours.Clear();
        _next = 0f;
    }

    private static void Look(Vector3 eye)
    {
        _few ??= Few();
        Ours.Keys.Where(one => one == null).ToList().ForEach(one => Ours.Remove(one));
        var lamps = LightFlicker.Instances.OfType<LightFlicker>().Where(one => one != null)
            .Select(one => one.GetComponent<Light>())
            .Where(one => one != null && one.isActiveAndEnabled && one.shadows != LightShadows.None)
            .OrderBy(one => (one.transform.position - eye).sqrMagnitude).ToList();
        for (int i = 0; i < lamps.Count; i++)
        {
            bool few = i >= Nearest;
            if (few && !Ours.ContainsKey(lamps[i]))
            {
                Ours[lamps[i]] = lamps[i].layerShadowCullDistances;
                lamps[i].layerShadowCullDistances = _few;
            }
            else if (!few && Ours.ContainsKey(lamps[i]))
            {
                GiveBack(lamps[i]);
                Ours.Remove(lamps[i]);
            }
            else
            {
                // it stays as it is
            }
        }

        RuleLog.Decision("LampShadows.Look", lamps.Count);
    }

    private static void GiveBack(Light lamp)
    {
        if (lamp != null)
        {
            lamp.layerShadowCullDistances = Ours[lamp];
        }

        RuleLog.Decision("LampShadows.GiveBack", lamp != null);
    }

    // zero means no limit, so a very short distance stands for never
    private static float[] Few()
    {
        float[] distances = new float[Layers];
        foreach (int layer in Small.Select(LayerMask.NameToLayer).Where(one => one >= 0))
        {
            distances[layer] = Never;
        }

        return RuleLog.Decision("LampShadows.Few", distances);
    }
}
