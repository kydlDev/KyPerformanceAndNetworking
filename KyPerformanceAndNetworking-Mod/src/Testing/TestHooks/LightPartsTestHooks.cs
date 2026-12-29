// LightPartsTestHooks.cs - the DrakesTestLab hooks that show which lights are on and what each kind of saving brings.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Integrations.Harmony;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks for the lights of a farm. In the user's own farm they take nearly half of every frame
///     (2026-12-25): the engine draws every object again for every light that reaches it.
/// </summary>
internal static class LightPartsTestHooks
{
    private const float Together = 5f;
    private const float FurtherForAll = 1.3f;
    private static readonly List<Action> Undo = new();

    private static readonly Dictionary<string, Func<List<Light>, int>> Ways = new()
    {
        ["nothing"] = _ => 0,
        ["none"] = all => Off(all),
        ["no plants"] = all => Off(Plants(all)),
        ["simple plants"] = all => Simple(Plants(all)),
        ["simple all"] = all => Simple(all),
        ["one each"] = _ => PerObject(1),
        ["two each"] = _ => PerObject(2),
        ["all lights"] = _ => Limits(-1, -1),
        ["no shadows"] = _ => Limits(LightLod.m_lightLimit, 0),
        ["one shadow"] = _ => Limits(LightLod.m_lightLimit, 1),
        ["ten lights"] = _ => Limits(10, Mathf.Min(3, LightLod.m_shadowLimit)),
        ["still"] = _ => Still(),
        ["reach 60"] = all => Reach(all, 0.6f),
        ["reach 40"] = all => Reach(all, 0.4f),
        ["no halo"] = _ => NoHalo(),
        ["reach 60 no halo"] = all => Reach(all, 0.6f) + NoHalo(),
        ["merged"] = all => Merge(all.Where(one => one.type == LightType.Point).ToList())
    };

    private static readonly AccessTools.FieldRef<LightLod, float> FullReach =
        AccessTools.FieldRefAccess<LightLod, float>("m_baseRange");

    /// Which lights are on now, the most common first, and how many lights an object may have.
    [TestHook("KyPerformanceAndNetworking.lightsHere")]
    private static string LightsHere()
    {
        List<Light> all = On();
        var kinds = all.GroupBy(NameOf).OrderByDescending(kind => kind.Count()).Take(14)
            .Select(kind => $"{kind.Key} {kind.Count()} (range {kind.First().range:0.#}, {kind.First().renderMode}, " +
                            $"shadows {kind.Count(one => one.shadows != LightShadows.None)})").ToList();
        string text = $"{all.Count} lights on, {QualitySettings.pixelLightCount} for each object, limits " +
                      $"{LightLod.m_lightLimit}/{LightLod.m_shadowLimit}: {string.Join("; ", kinds)}";
        ModLog.Info($"LightPartsTestHooks.LightsHere: {text}");
        return text;
    }

    /// How many sounds that go on and on pause now, and why. Returns the text.
    [TestHook("KyPerformanceAndNetworking.soundsHere")]
    private static string SoundsHere()
    {
        string text = FarSounds.Text();
        ModLog.Info($"LightPartsTestHooks.SoundsHere: {text}");
        return text;
    }

    /// How many far particles and tiny things are left out now. Returns the text.
    [TestHook("KyPerformanceAndNetworking.farPartsHere")]
    private static string FarPartsHere()
    {
        string text = $"{FarPictures.Particles.Text()}; {FarPictures.Tiny.Text()}";
        ModLog.Info($"LightPartsTestHooks.FarPartsHere: {text}");
        return text;
    }

    /// With more smoke than room: new puffs fade from the start, or live long as before. Returns which.
    [TestHook("KyPerformanceAndNetworking.smokeFadesAtOnce")]
    private static bool SmokeFadesAtOnce(bool on)
    {
        SmokeLimitPatch.FadesAtOnce = on;
        ModLog.Info($"LightPartsTestHooks.SmokeFadesAtOnce: {on}");
        return SmokeLimitPatch.FadesAtOnce;
    }

    /// Stops the day at a time: 0 is midnight, 0.5 is noon, less than 0 lets it go on. Returns the time.
    [TestHook("KyPerformanceAndNetworking.timeOfDay")]
    private static string TimeOfDay(float share)
    {
        EnvMan.instance.m_debugTimeOfDay = share >= 0f;
        EnvMan.instance.m_debugTime = Mathf.Max(0f, share);
        return $"time {share:0.00}";
    }

    /// Changes one thing about the lights and everything else back. "nothing" is the plain game. Returns how many.
    [TestHook("KyPerformanceAndNetworking.lightsAs")]
    private static string LightsAs(string way)
    {
        Undo.ForEach(step => step());
        Undo.Clear();
        List<Light> all = On();
        if (!Ways.TryGetValue(way, out Func<List<Light>, int> change))
        {
            throw new ArgumentException($"unknown way {way}");
        }

        int changed = change(all);
        ModLog.Info($"LightPartsTestHooks.LightsAs: {way}, {changed} of {all.Count} lights changed");
        return $"lights {way}: {changed}";
    }

    private static List<Light> Plants(List<Light> all)
    {
        return all.Where(one => one.GetComponentInParent<Pickable>() != null).ToList();
    }

    private static int Limits(int lights, int shadows)
    {
        (int beforeLights, int beforeShadows) = (LightLod.m_lightLimit, LightLod.m_shadowLimit);
        LightLod.m_lightLimit = lights;
        LightLod.m_shadowLimit = shadows;
        Undo.Add(() =>
        {
            LightLod.m_lightLimit = beforeLights;
            LightLod.m_shadowLimit = beforeShadows;
        });
        return lights;
    }

    private static int Reach(List<Light> lights, float share)
    {
        foreach (Light one in lights)
        {
            float before = one.range;
            one.range = before * share;
            Undo.Add(() => one.range = before);

            // the game brings every light back to this reach within a second
            if (one.TryGetComponent(out LightLod lod))
            {
                float usual = FullReach(lod);
                FullReach(lod) = usual * share;
                Undo.Add(() => FullReach(lod) = usual);
            }
        }

        return lights.Count;
    }

    // the round glow around a flame
    private static int NoHalo()
    {
        var halos = Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsSortMode.None)
            .Where(one => one.enabled && one.name == "flare").ToList();
        halos.ForEach(one => one.enabled = false);
        Undo.Add(() => halos.Where(one => one != null).ToList().ForEach(one => one.enabled = true));
        return halos.Count;
    }

    // flames flicker, but their light stays in one place
    private static int Still()
    {
        var all = Object.FindObjectsByType<LightFlicker>(FindObjectsSortMode.None).ToList();
        foreach (LightFlicker one in all)
        {
            float before = one.m_movement;
            one.m_movement = 0f;
            Undo.Add(() => one.m_movement = before);
        }

        return all.Count;
    }

    // one light stands for its neighbours: brighter and a little wider
    private static int Merge(List<Light> lights)
    {
        int gone = 0;
        while (lights.Count > 0)
        {
            Light first = lights[0];
            Vector3 at = first.transform.position;
            var near = lights.Where(one => Vector3.Distance(one.transform.position, at) < Together).ToList();
            lights.RemoveAll(near.Contains);
            Off(near.Skip(1).ToList());
            (float range, float bright) = (first.range, first.intensity);
            first.range = range * (near.Count > 1 ? FurtherForAll : 1f);
            first.intensity = bright * Mathf.Sqrt(near.Count);
            Undo.Add(() => (first.range, first.intensity) = (range, bright));
            gone += near.Count - 1;
        }

        return gone;
    }

    private static List<Light> On()
    {
        return Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .Where(one => one.isActiveAndEnabled && one.type != LightType.Directional).ToList();
    }

    private static string NameOf(Light one)
    {
        ZNetView owner = one.GetComponentInParent<ZNetView>();
        return owner != null ? Utils.GetPrefabName(owner.gameObject) : one.transform.root.name;
    }

    private static int Off(List<Light> lights)
    {
        lights.ForEach(one => one.gameObject.SetActive(false));
        Undo.Add(() => lights.Where(one => one != null).ToList().ForEach(one => one.gameObject.SetActive(true)));
        return lights.Count;
    }

    // lit corner by corner together with the picture, not in a picture of their own
    private static int Simple(List<Light> lights)
    {
        foreach (Light one in lights)
        {
            LightRenderMode before = one.renderMode;
            one.renderMode = LightRenderMode.ForceVertex;
            Undo.Add(() => Set(one, before));
        }

        return lights.Count;
    }

    private static void Set(Light one, LightRenderMode mode)
    {
        if (one != null)
        {
            one.renderMode = mode;
        }
    }

    private static int PerObject(int count)
    {
        int before = QualitySettings.pixelLightCount;
        QualitySettings.pixelLightCount = count;
        Undo.Add(() => QualitySettings.pixelLightCount = before);
        return before;
    }
}
