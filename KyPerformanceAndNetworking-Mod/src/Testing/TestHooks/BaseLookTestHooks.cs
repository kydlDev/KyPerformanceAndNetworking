// BaseLookTestHooks.cs - the DrakesTestLab hooks that tell how a base is drawn now.

using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>The DrakesTestLab hooks that tell how a base is drawn now.</summary>
internal static class BaseLookTestHooks
{
    private const int MostKinds = 70;

    /// Gives the blocks of buildings another limit of memory; 0 is the usual one, -1 none. Returns it.
    [TestHook("KyPerformanceAndNetworking.blockMemory")]
    private static string BlockMemory(int megabytes)
    {
        FarBuildings.TestMegabytes = megabytes;
        if (megabytes <= 0)
        {
            FarBuildings.Forget();
        }

        return $"limit {megabytes} MB";
    }

    /// Which building pieces are drawn one by one now, and why? The log has the list, the largest numbers first.
    [TestHook("KyPerformanceAndNetworking.drawnSingly")]
    private static string DrawnSingly()
    {
        var single = WearNTear.GetAllInstances().Select(piece => (Kind: Utils.GetPrefabName(piece.gameObject),
            Why: FarBuildings.WhySingle(piece), Plain: PieceKinds.IsPlain(piece),
            Parts: piece.GetComponentsInChildren<Renderer>().Where(one => one.enabled).ToList())).ToList();
        int all = single.Count;
        single.RemoveAll(one => one.Parts.Count == 0);
        foreach (IGrouping<(string Why, bool Plain), (string Kind, string Why, bool Plain, List<Renderer> Parts)> why in
                 single.GroupBy(one => (one.Why, one.Plain)).OrderByDescending(one => one.Count()))
        {
            ModLog.Info($"DrawnSingly: {why.Key.Why}, plain={why.Key.Plain}: {why.Count()} piece(s), " +
                        $"{why.Sum(one => one.Parts.Count)} part(s), " +
                        $"{why.Sum(one => one.Parts.Count(part => part.isVisible))} seen");
        }

        foreach (IGrouping<(string Kind, string Why), (string Kind, string Why, bool Plain, List<Renderer> Parts)> kind
                 in single.GroupBy(one => (one.Kind, one.Why))
                     .OrderByDescending(one => one.Sum(piece => piece.Parts.Count)).Take(MostKinds))
        {
            ModLog.Info($"DrawnSingly kind: {kind.Key.Kind}, {kind.Key.Why}, plain={kind.First().Plain}: " +
                        $"{kind.Count()} piece(s), {kind.Sum(one => one.Parts.Count)} part(s), " +
                        $"{kind.Sum(one => one.Parts.Count(part => part.isVisible))} seen");
        }

        return $"singly: {single.Count} of {all} pieces, {single.Sum(one => one.Parts.Count)} parts";
    }

    /// The layers of the weather that is on now: how many particles, how large, and what they are made of.
    [TestHook("KyPerformanceAndNetworking.weatherLayers")]
    private static string WeatherLayers()
    {
        List<Renderer> layers = BasePartsTestHooks.Weather();
        for (int i = 0; i < layers.Count; i++)
        {
            ParticleSystem system = layers[i].GetComponent<ParticleSystem>();
            Material material = layers[i].sharedMaterial;
            string what = system == null
                ? "no particles"
                : $"{system.particleCount} of {system.main.maxParticles} particles, size " +
                  $"{system.main.startSize.constantMin:0.##} to {system.main.startSize.constantMax:0.##}, " +
                  $"{system.emission.rateOverTime.constantMax:0} a second, live " +
                  $"{system.main.startLifetime.constantMax:0.#}s, {((ParticleSystemRenderer)layers[i]).renderMode}, " +
                  $"largest {((ParticleSystemRenderer)layers[i]).maxParticleSize}, colour " +
                  $"{system.main.startColor.color}";
            ModLog.Info($"WeatherLayers {i}: {layers[i].transform.parent?.name}/{layers[i].name}, " +
                        $"{material?.shader.name}, {material?.mainTexture?.name}, queue {material?.renderQueue}, " +
                        $"{what}, box {layers[i].bounds.size}, " +
                        $"{string.Join(" ", material?.shaderKeywords ?? new string[0])}");
        }

        string text = $"{layers.Count} layers of {EnvMan.instance.GetCurrentEnvironment().m_name}, fog " +
                      $"{RenderSettings.fogDensity:0.0000} {RenderSettings.fogMode}, on={RenderSettings.fog}";
        ModLog.Info($"WeatherLayers: {text}");
        return text;
    }
}
