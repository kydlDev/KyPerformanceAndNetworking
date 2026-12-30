// SliderTestHooks.cs - the DrakesTestLab hooks that count what a slider really changes in the game.

// kydl:read-only-observer - it counts particles and lights; it drives nobody.

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks that count what a slider really changes in the game (user, 2026-12-29: it cannot say 10 %
///     and give 50 %). They never look at the setting: they count what is there, over several seconds, and compare it
///     with the same scene at 100 %.
/// </summary>
internal static class SliderTestHooks
{
    private const float Wide = 2f;
    private const float HalfHouse = 3f;
    private const float HalfRoof = 0.5f;
    private const float QuarterTurn = 90f;

    // a floor of planks lets the rain through and is no roof for the game
    private const string Roof = "stone_floor_2x2";

    private const int Storeys = 2;
    private const int WallsEach = 4;
    private const float Whole = 100f;
    private const float LeastGlow = 0.5f;
    private const float NearPlant = 5f;

    private static readonly AccessTools.FieldRef<EnvMan, GameObject[]> Weather =
        AccessTools.FieldRefAccess<EnvMan, GameObject[]>("m_currentPSystems");

    private static readonly Dictionary<string, Func<double>> Amounts = new()
    {
        ["rain"] = () => Clouds(false).Sum(one => one.particleCount),
        ["haze"] = () => Clouds(true).Sum(one => one.particleCount),
        ["hazeLimit"] = () => Clouds(true).Sum(one => one.main.maxParticles),
        ["plantLight"] = () => Plants().SelectMany(one => one.GetComponentsInChildren<Light>())
            .Where(one => one.enabled).Sum(one => one.intensity),
        ["bees"] = () => Object.FindObjectsByType<Beehive>(FindObjectsSortMode.None)
            .Where(one => one.m_beeEffect != null)
            .SelectMany(one => one.m_beeEffect.GetComponentsInChildren<ParticleSystem>()).Sum(one => one.particleCount),
        ["plantFlare"] = () => Plants().SelectMany(one => one.GetComponentsInChildren<ParticleSystem>())
            .Where(one => one.main.startSize.constantMax >= LeastGlow).Sum(one => one.main.startColor.colorMax.a)
    };

    private static readonly Dictionary<string, double> Usual = new();
    private static readonly HashSet<Smoke> Before = new();
    private static string _what = "";
    private static double _sum;
    private static int _looks;

    /// The weather of the game with this name from now on ("" gives it back). Returns the one that is on.
    [TestHook("KyPerformanceAndNetworking.sky")]
    internal static string Sky(string name)
    {
        EnvMan.instance.m_debugEnv = name;
        string now = EnvMan.instance.GetCurrentEnvironment()?.m_name ?? "";
        ModLog.Info($"SliderTestHooks.Sky: {name}, now {now}");
        return now;
    }

    /// A closed house around the player, 6 m wide, for the shelter of the game. Returns the pieces.
    [TestHook("KyPerformanceAndNetworking.smallHouse")]
    private static int SmallHouse()
    {
        Vector3 middle = SceneTestHooks.PlaceHere();
        float ground = ZoneSystem.instance.GetGroundHeight(middle);
        int count = 0;
        for (int i = -1; i <= 1; i++)
        {
            for (int storey = 0; storey < Storeys; storey++)
            {
                float height = ground + 1f + storey * Wide;
                Wall(middle + new Vector3(i * Wide, 0f, HalfHouse), height, 0f);
                Wall(middle + new Vector3(i * Wide, 0f, -HalfHouse), height, 0f);
                Wall(middle + new Vector3(HalfHouse, 0f, i * Wide), height, QuarterTurn);
                Wall(middle + new Vector3(-HalfHouse, 0f, i * Wide), height, QuarterTurn);
                count += WallsEach;
            }

            for (int k = -1; k <= 1; k++)
            {
                SceneTestHooks.Put(Roof, middle + new Vector3(i * Wide, 0f, k * Wide),
                    ground + Storeys * Wide + HalfRoof, 1, 0);
                count++;
            }
        }

        ModLog.Info($"SliderTestHooks.SmallHouse: {count} piece(s) at {middle}");
        return count;
    }

    /// Is the player in shelter, as the game sees it?
    [TestHook("KyPerformanceAndNetworking.inShelter")]
    private static bool InShelter()
    {
        return Player.m_localPlayer.InShelter();
    }

    /// Counts in every frame from now on: rain, haze, hazeLimit, plantLight, plantFlare. Returns how many there are.
    [TestHook("KyPerformanceAndNetworking.amountBegin")]
    private static double Begin(string what)
    {
        double now = Amounts[what]();
        FeatureBook.Quit(Look);
        (_what, _sum, _looks) = (what, 0d, 0);
        FeatureBook.Listen(Look);
        ModLog.Info($"SliderTestHooks.Begin: {what}, {now:0.00} now");
        return now;
    }

    /// The usual amount since the begin becomes the whole (100 %). Returns it; 0 means that nothing is there to
    /// compare.
    [TestHook("KyPerformanceAndNetworking.amountIsWhole")]
    private static double IsWhole()
    {
        double usual = End();
        Usual[_what] = usual;
        ModLog.Info($"SliderTestHooks.IsWhole: {_what}, {usual:0.00}");
        return usual;
    }

    /// The usual amount since the begin, in percent of the whole.
    [TestHook("KyPerformanceAndNetworking.amountPercent")]
    private static double Percent()
    {
        double usual = End();
        double whole = Usual.TryGetValue(_what, out double known) ? known : 0d;
        double percent = whole > 0d ? usual / whole * Whole : -1d;
        ModLog.Info($"SliderTestHooks.Percent: {_what}, {usual:0.00} of {whole:0.00}, returns {percent:0.0}");
        return Math.Round(percent, 1);
    }

    /// Only puffs of smoke that come after this count. Returns how many there are already.
    [TestHook("KyPerformanceAndNetworking.smokeBegin")]
    private static int SmokeBegin()
    {
        Before.Clear();
        Before.UnionWith(Object.FindObjectsByType<Smoke>(FindObjectsSortMode.None));
        ModLog.Info($"SliderTestHooks.SmokeBegin: {Before.Count} puff(s) do not count");
        return Before.Count;
    }

    /// How many puffs came since then.
    [TestHook("KyPerformanceAndNetworking.smokePuffs")]
    private static int SmokePuffs()
    {
        return Fresh().Count;
    }

    /// How many of a hundred of them are drawn.
    [TestHook("KyPerformanceAndNetworking.smokePercent")]
    private static double SmokePercent()
    {
        List<Smoke> fresh = Fresh();
        int drawn = fresh.Count(one => one.TryGetComponent(out MeshRenderer look) && look.enabled);
        double percent = fresh.Count == 0 ? -1d : drawn * Whole / fresh.Count;
        ModLog.Info($"SliderTestHooks.SmokePercent: {drawn} of {fresh.Count}, returns {percent:0.0}");
        return Math.Round(percent, 1);
    }

    private static List<Smoke> Fresh()
    {
        return Object.FindObjectsByType<Smoke>(FindObjectsSortMode.None).Where(one => !Before.Contains(one)).ToList();
    }

    private static void Look(float now)
    {
        _sum += Amounts[_what]();
        _looks++;
    }

    private static double End()
    {
        FeatureBook.Quit(Look);
        return _looks == 0 ? 0d : _sum / _looks;
    }

    // the weather around the player without mist; the clouds of a storm are the large ones
    private static IEnumerable<ParticleSystem> Clouds(bool haze)
    {
        return (Weather(EnvMan.instance) ?? new GameObject[0])
            .Where(one => one != null && one.GetComponentInChildren<ParticleMist>(true) == null)
            .SelectMany(one => one.GetComponentsInChildren<ParticleSystem>())
            .Where(one => one.main.startSize.constantMax >= HazeRules.LeastSize == haze);
    }

    // near enough that the light of a plant is not faded by the distance
    /// <summary>Around the player, not the camera: that one can stand metres behind the plants.</summary>
    private static IEnumerable<Pickable> Plants()
    {
        Vector3 me = Player.m_localPlayer.transform.position;
        var near = Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None)
            .Where(one => Vector3.Distance(one.transform.position, me) < NearPlant).ToList();
        ModLog.Verbose($"SliderTestHooks.Plants: {near.Count} within {NearPlant} m, " +
                       $"{near.Sum(one => one.GetComponentsInChildren<Light>().Count(light => light.enabled))} lit " +
                       $"light(s), camera {Vector3.Distance(Utils.GetMainCamera().transform.position, me):0.0} m");
        return near;
    }

    private static void Wall(Vector3 at, float height, float angle)
    {
        SceneTestHooks.Put("woodwall", at, height, 1, 0).transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }
}
