// LightView.cs - Which lights can reach the picture? (REN-09)

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Which lights can reach the picture (REN-09)? A light counts as long as any part of its reach is in view, also
///     when the lamp itself is behind you. The place of a light is read again every half second, with room for one that
///     is carried.
/// </summary>
internal static class LightView
{
    private const float ReadAgain = 0.5f;

    // a runner with a torch comes 4 m far in that time
    private const float Room = 6f;
    private const int CleanAt = 5000;

    private static readonly Dictionary<LightFlicker, (Vector3 Place, float Until)> Places = new();
    private static readonly Plane[] Sides = new Plane[6];
    private static int _frame = -1;
    private static bool _known;

    /// <summary>
    ///     Expected outcome: true when the light may be in the picture, or nothing is known about the picture.
    /// </summary>
    internal static bool Reaches(LightFlicker flicker, Light light)
    {
        Look();
        bool reaches = !_known || InView(PlaceOf(flicker), light.range + Room);
        AmbienceFeature.Lights.Counter.Count(reaches);
        if (RuleLog.Due("LightView.Reaches", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightView.Reaches", RuleLog.DetailSeconds, $"LightView.Reaches: {flicker.name}, returns " +
                                                                      $"{reaches}");
        }

        return reaches;
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LightView.Forget: {Places.Count} light(s)");
        Places.Clear();
        _frame = -1;
    }

    // the edges of the picture, once per frame
    private static void Look()
    {
        if (_frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            Camera camera = Utils.GetMainCamera();
            _known = camera != null;
            if (_known)
            {
                GeometryUtility.CalculateFrustumPlanes(camera, Sides);
            }
        }

        if (RuleLog.Due("LightView.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightView.Look", RuleLog.DetailSeconds, $"LightView.Look: frame {_frame}, a " +
                                                                   $"camera={_known}");
        }
    }

    private static Vector3 PlaceOf(LightFlicker flicker)
    {
        if (!Places.TryGetValue(flicker, out (Vector3 Place, float Until) last) || last.Until < Time.time)
        {
            if (Places.Count > CleanAt)
            {
                Places.Clear();
            }

            last = (flicker.transform.position, Time.time + ReadAgain);
            Places[flicker] = last;
        }

        if (RuleLog.Due("LightView.PlaceOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightView.PlaceOf", RuleLog.DetailSeconds, $"LightView.PlaceOf: {Places.Count} known, at " +
                                                                      $"{last.Place}");
        }

        return last.Place;
    }

    private static bool InView(Vector3 place, float reach)
    {
        bool inside = true;
        for (int i = 0; i < Sides.Length && inside; i++)
        {
            inside = Sides[i].GetDistanceToPoint(place) > -reach;
        }

        if (RuleLog.Due("LightView.InView", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightView.InView", RuleLog.DetailSeconds, $"LightView.InView: {place}, reach {reach:0}, " +
                                                                     $"returns {inside}");
        }

        return inside;
    }
}
