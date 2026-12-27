// LightView.cs - Which lights can reach the picture? (REN-09)

using System.Collections.Generic;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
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

    // by number: a list of the lights themselves kept them in memory (SAV-16)
    private static readonly Dictionary<int, (Vector3 Place, float Until)> Places = new();
    private static readonly Dictionary<int, float> NextAt = new();
    private static readonly Plane[] Sides = new Plane[6];
    private static int _frame = -1;
    private static bool _known;
    private static Vector3 _eye;

    /// <summary>
    ///     Expected outcome: true when the light may be in the picture, or nothing is known about the picture.
    /// </summary>
    internal static bool Reaches(LightFlicker flicker, Light light)
    {
        Look();
        Vector3 place = PlaceOf(flicker);
        bool reaches = !_known || (InView(place, light.range + Room) && IsDue(flicker, place));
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
        NextAt.Clear();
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
                _eye = camera.transform.position;
                GeometryUtility.CalculateFrustumPlanes(camera, Sides);
            }
        }

        if (RuleLog.Due("LightView.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LightView.Look", RuleLog.DetailSeconds, $"LightView.Look: frame {_frame}, a " +
                                                                   $"camera={_known}");
        }
    }

    // a far lamp waits for its next turn
    private static bool IsDue(LightFlicker flicker, Vector3 place)
    {
        float pause = FlickerPace.Pause(Vector3.Distance(place, _eye));
        int number = flicker.GetInstanceID();
        bool due = pause <= 0f || !NextAt.TryGetValue(number, out float next) || Time.time >= next;
        if (due && pause > 0f)
        {
            NextAt[number] = Time.time + pause;
        }

        return RuleLog.Decision("LightView.IsDue", due);
    }

    private static Vector3 PlaceOf(LightFlicker flicker)
    {
        int number = flicker.GetInstanceID();
        if (!Places.TryGetValue(number, out (Vector3 Place, float Until) last) || last.Until < Time.time)
        {
            if (Places.Count > CleanAt)
            {
                Places.Clear();
                NextAt.Clear();
            }

            last = (flicker.transform.position, Time.time + ReadAgain);
            Places[number] = last;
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
