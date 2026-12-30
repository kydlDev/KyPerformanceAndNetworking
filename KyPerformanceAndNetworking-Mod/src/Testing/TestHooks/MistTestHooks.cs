// MistTestHooks.cs - the DrakesTestLab hooks of the scene in the mist.

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the scene in the mist: sources and wisp lights around the player, on any land.
/// </summary>
internal static class MistTestHooks
{
    private const float SourceRadius = 50f, SourceHeight = 10f, LightRange = 8f;

    private static readonly AccessTools.FieldRef<ParticleMist, ParticleSystem> Clouds =
        AccessTools.FieldRefAccess<ParticleMist, ParticleSystem>("m_ps");

    private static readonly List<GameObject> Made = new();
    private static string _weather;

    /// Weather with mist, sources in a ring and lights near the player. Returns the name of the weather.
    [TestHook("KyPerformanceAndNetworking.mistOn")]
    private static string MistOn(int sources, int lights)
    {
        EnvSetup misty = EnvMan.instance.m_environments.First(one =>
            one.m_psystems != null && one.m_psystems.Any(thing =>
                thing != null && thing.GetComponentInChildren<ParticleMist>(true) != null));
        _weather = EnvMan.instance.m_debugEnv;
        EnvMan.instance.m_debugEnv = misty.m_name;

        // the lab's command mod hides the mist from players in god mode
        Player.m_localPlayer.SetGodMode(false);
        Vector3 here = Player.m_localPlayer.transform.position;
        for (int i = 0; i < sources; i++)
        {
            Mister one = Thing("KyPAN mist", here, i, sources, 15f + i % 5 * 20f).AddComponent<Mister>();
            (one.m_radius, one.m_height) = (SourceRadius, SourceHeight);
        }

        for (int i = 0; i < lights; i++)
        {
            GameObject one = Thing("KyPAN light", here, i, lights, 6f + i % 4 * 8f);
            one.AddComponent<ParticleSystemForceField>().endRange = LightRange;
            one.AddComponent<Demister>();
        }

        return $"weather {misty.m_name}, {Mister.GetMisters().Count} source(s)";
    }

    /// Makes sure that the mist runs, whatever the weather does meanwhile. Returns what is known about it.
    [TestHook("KyPerformanceAndNetworking.mistRuns")]
    private static string MistRuns()
    {
        ParticleMist mist = ParticleMist.instance;
        ParticleSystem clouds = mist == null ? null : Clouds(mist);
        bool ran = clouds != null && clouds.emission.enabled;
        if (clouds != null)
        {
            ParticleSystem.EmissionModule emission = clouds.emission;
            emission.enabled = true;
            clouds.Play();
        }

        Vector3 player = Player.m_localPlayer.transform.position;
        float away = mist == null ? -1f : Vector3.Distance(mist.transform.position, player);
        string text = $"mist here={mist != null}, active={mist != null && mist.isActiveAndEnabled}, ran={ran}, " +
                      $"weather={EnvMan.instance.GetCurrentEnvironment()?.m_name}, away={away:0}m, " +
                      $"clouds={(clouds == null ? -1 : clouds.particleCount)}, sources={Mister.GetMisters().Count}";
        ModLog.Info($"MistTestHooks.MistRuns: {text}");
        return text;
    }

    /// How many clouds of mist there are now.
    [TestHook("KyPerformanceAndNetworking.mistClouds")]
    private static int MistClouds()
    {
        return ParticleMist.instance == null ? -1 : Clouds(ParticleMist.instance).particleCount;
    }

    /// The mist goes and the weather from before comes back. Returns how many things were taken away.
    [TestHook("KyPerformanceAndNetworking.mistOff")]
    internal static int MistOff()
    {
        int count = Made.Count;
        Made.ForEach(Object.Destroy);
        Made.Clear();
        EnvMan.instance.m_debugEnv = count > 0 ? _weather ?? "" : EnvMan.instance.m_debugEnv;
        Player.m_localPlayer.SetGodMode(true);
        ModLog.Info($"MistTestHooks.MistOff: {count} thing(s)");
        return count;
    }

    private static GameObject Thing(string name, Vector3 middle, int index, int count, float distance)
    {
        float turn = index * Mathf.PI * 2f / count;
        var made = new GameObject(name);
        made.transform.position = middle + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * distance;
        Made.Add(made);
        return made;
    }
}
