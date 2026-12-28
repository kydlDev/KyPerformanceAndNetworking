// DryHouses.cs - No snow, rain or ash is drawn under roofs and upper floors (REN-28).

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     No snow, rain or ash is drawn under roofs and upper floors (REN-28, user 2026-12-25). In the game a snowstorm
///     drives through walls, because its flakes and clouds touch nothing. Only the picture; what gets wet or cold stays
///     the same. The mist of the Mistlands is left alone, because it hides creatures.
/// </summary>
internal static class DryHouses
{
    // a flake of a storm flies less than half a metre in this time
    private const float LookSeconds = 0.025f;

    private static readonly AccessTools.FieldRef<EnvMan, GameObject[]> Weather =
        AccessTools.FieldRefAccess<EnvMan, GameObject[]>("m_currentPSystems");

    private static readonly Func<float, float, float, bool> Indoors = RoofMap.IsBelow;
    private static readonly List<ParticleSystem> Parts = new();
    private static readonly RoomInView Room = new();
    private static GameObject[] _weather;
    private static ParticleSystem.Particle[] _all = new ParticleSystem.Particle[1024];
    private static float _lastLook;

    internal static void Round(float now)
    {
        Camera camera = Utils.GetMainCamera();
        int gone = 0;
        bool looks = now - _lastLook >= LookSeconds && camera != null && Player.m_localPlayer != null;
        if (looks)
        {
            _lastLook = now;
            Follow(Weather(EnvMan.instance));
        }

        if (looks && Parts.Exists(part => part != null && part.particleCount > 0))
        {
            RoofMap.Begin(Player.m_localPlayer.transform.position);
            StormView view = ViewOf(camera);
            Room.Look(view, Indoors);
            gone = Parts.Sum(part => TakeOut(part, view));
            DrawingFeature.DryRooms.Counter.Count(gone > 0);
        }

        if (RuleLog.Due("DryHouses.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DryHouses.Round", RuleLog.DetailSeconds, $"DryHouses.Round: {Parts.Count} part(s) of the " +
                                                                    $"weather, {gone} flake(s) gone");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"DryHouses.Forget: {Parts.Count} part(s)");
        Parts.Clear();
        _weather = null;
        RoofMap.Forget();
    }

    private static StormView ViewOf(Camera camera)
    {
        Transform eye = camera.transform;
        Vector3 at = eye.position;
        float height = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        var view = new StormView(Of(at), Of(eye.forward), Of(eye.right), Of(eye.up), (height * camera.aspect, height),
            RoofMap.IsBelow(at.x, at.y, at.z));
        if (RuleLog.Due("DryHouses.ViewOf", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DryHouses.ViewOf", RuleLog.DetailSeconds, $"DryHouses.ViewOf: at {at}, in a " +
                                                                     $"house={view.InHouse}");
        }

        return view;
    }

    // the flakes of the weather before still fly for some seconds
    private static void Follow(GameObject[] weather)
    {
        if (!ReferenceEquals(weather, _weather))
        {
            _weather = weather;
            Parts.RemoveAll(part => part == null || part.particleCount == 0);
            Parts.AddRange((weather ?? Array.Empty<GameObject>())
                .Where(one => one != null && one.GetComponentInChildren<ParticleMist>(true) == null)
                .SelectMany(one => one.GetComponentsInChildren<ParticleSystem>(true))
                .Where(part => part.main.simulationSpace == ParticleSystemSimulationSpace.World).Except(Parts)
                .ToList());
        }

        if (RuleLog.Due("DryHouses.Follow", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DryHouses.Follow", RuleLog.DetailSeconds, $"DryHouses.Follow: {Parts.Count} part(s)");
        }
    }

    // it stays in the list, too small to be seen: every flake that leaves the list is made again above the roof, and
    // with a house in the storm most would then be new ones high up, so the storm outside would get thin. Behind the
    // house it is seen again.
    private static int TakeOut(ParticleSystem part, StormView view)
    {
        int count = part == null ? 0 : part.particleCount;
        int gone = 0;
        int changed = 0;
        if (count > 0)
        {
            if (_all.Length < count)
            {
                _all = new ParticleSystem.Particle[count * Units.Twice];
            }

            count = part.GetParticles(_all);
            for (int i = 0; i < count; i++)
            {
                float size = _all[i].startSize;
                bool inside = StormPicture.IsInHouse(Of(_all[i].position), FlakeSize.Real(size), view, Room, Indoors);
                float factor = FlakeSize.Factor(size, inside);
                gone += inside ? 1 : 0;
                if (Math.Abs(factor - 1f) > 0f)
                {
                    _all[i].startSize3D *= factor;
                    changed++;
                }
            }

            if (changed > 0)
            {
                part.SetParticles(_all, count);
            }
        }

        if (RuleLog.Due("DryHouses.TakeOut", RuleLog.DetailSeconds))
        {
            RuleLog.Every("DryHouses.TakeOut", RuleLog.DetailSeconds, $"DryHouses.TakeOut: {gone} of {count} in " +
                                                                      $"houses, {changed} changed");
        }

        return gone;
    }

    private static (float X, float Y, float Z) Of(Vector3 place)
    {
        return RuleLog.Decision("DryHouses.Of", (place.x, place.y, place.z));
    }
}
