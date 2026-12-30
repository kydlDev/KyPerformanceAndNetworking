// LampTestHooks.cs - the DrakesTestLab hooks of the trial with one lamp: the shadow of walls is kept (REN-39, way B).

using System;
using System.Collections.Generic;
using System.Linq;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace KyPerformanceAndNetworking.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks of the trial with ONE lamp (REN-39, way B). First the whole shadow picture of the nearest
///     lamp is copied, then walls are left out of it and the copy is put back before the moving things are drawn. It
///     shows whether the engine allows that at all; pictures decide.
/// </summary>
internal static class LampTestHooks
{
    private const int Faces = 6;
    private const int Side = 512;
    private const int DepthBits = 16;
    private const int Layers = 32;
    private const float Never = 0.01f;

    private static readonly string[] Still =
        { "Default", "static_solid", "Default_small", "terrain", "piece", "piece_nonsolid" };

    private static readonly ShadowMapPass[] Passes =
    {
        ShadowMapPass.PointlightPositiveX, ShadowMapPass.PointlightNegativeX, ShadowMapPass.PointlightPositiveY,
        ShadowMapPass.PointlightNegativeY, ShadowMapPass.PointlightPositiveZ, ShadowMapPass.PointlightNegativeZ
    };

    private static readonly List<(LightEvent When, CommandBuffer Orders)> Added = new();
    private static float[] _distances;
    private static RenderTexture _kept;
    private static Light _lamp;
    private static LightLod _lod;
    private static int _size;

    /// Takes the nearest lamp with shadows; from now on its shadow picture is copied in each frame. Returns its place.
    // the game's own distance rule of the light would take the shadows away again
    private static void MakeShadowed(Light lamp)
    {
        _lod = lamp == null ? null : lamp.GetComponent<LightLod>();
        if (_lod != null)
        {
            _lod.StopAllCoroutines();
            _lod.enabled = false;
        }

        if (lamp != null)
        {
            lamp.shadows = LightShadows.Soft;
        }

        ModLog.Info($"LampTestHooks.MakeShadowed: lamp={lamp != null}, distance rule={_lod != null}");
    }

    [TestHook("KyPerformanceAndNetworking.lampKeepBegin")]
    private static string LampKeepBegin()
    {
        LampKeepEnd();
        Vector3 here = Player.m_localPlayer.transform.position;
        _lamp = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
            .Where(one => one.isActiveAndEnabled && one.type == LightType.Point && one.shadows != LightShadows.None)
            .OrderBy(one => (one.transform.position - here).sqrMagnitude).FirstOrDefault();
        if (_lamp == null)
        {
            _lamp = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(one => one.isActiveAndEnabled && one.type == LightType.Point)
                .OrderBy(one => (one.transform.position - here).sqrMagnitude).FirstOrDefault();
            MakeShadowed(_lamp);
        }

        if (_lamp == null)
        {
            string all = string.Join("; ", Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(one => one.type == LightType.Point).Take(8)
                .Select(one => $"{one.transform.root.name} {Vector3.Distance(here, one.transform.position):0}m " +
                               $"on={one.isActiveAndEnabled} shadows={one.shadows}"));
            return $"FAIL: no lamp with shadows is near, these are there: {all}";
        }

        (_distances, _size) = (_lamp.layerShadowCullDistances, _lamp.shadowCustomResolution);
        _lamp.shadowCustomResolution = Side;
        var form = new RenderTextureDescriptor(Side, Side, RenderTextureFormat.Shadowmap, DepthBits);
        form.dimension = TextureDimension.Cube;
        _kept = new RenderTexture(form);
        bool made = _kept.Create();
        Order(LightEvent.AfterShadowMapPass, (orders, face) =>
            orders.CopyTexture(BuiltinRenderTextureType.CurrentActive, face, 0, _kept, face, 0));
        string text = $"{_lamp.transform.root.name} {Vector3.Distance(here, _lamp.transform.position):0.0}m away, " +
                      $"copy made={made}, copies allowed: {SystemInfo.copyTextureSupport}";
        ModLog.Info($"LampTestHooks.LampKeepBegin: {text}");
        return text;
    }

    /// From now on walls are left out of the shadow picture and the copy is put back instead.
    [TestHook("KyPerformanceAndNetworking.lampKeepUse")]
    private static string LampKeepUse()
    {
        if (_lamp == null)
        {
            return "FAIL: lampKeepBegin comes first";
        }

        TakeAway();
        float[] distances = new float[Layers];
        foreach (int layer in Still.Select(LayerMask.NameToLayer).Where(one => one >= 0))
        {
            distances[layer] = Never;
        }

        _lamp.layerShadowCullDistances = distances;
        Order(LightEvent.BeforeShadowMapPass, (orders, face) =>
            orders.CopyTexture(_kept, face, 0, BuiltinRenderTextureType.CurrentActive, face, 0));
        ModLog.Info($"LampTestHooks.LampKeepUse: {Added.Count} order(s)");
        return "used";
    }

    /// Everything as in the game again.
    [TestHook("KyPerformanceAndNetworking.lampKeepEnd")]
    internal static string LampKeepEnd()
    {
        TakeAway();
        if (_lod != null)
        {
            _lod.enabled = true;
            _lod = null;
        }

        if (_lamp != null)
        {
            _lamp.layerShadowCullDistances = _distances;
            _lamp.shadowCustomResolution = _size;
        }

        if (_kept != null)
        {
            _kept.Release();
            Object.Destroy(_kept);
        }

        ModLog.Verbose($"LampTestHooks.LampKeepEnd: lamp={_lamp != null}");
        (_lamp, _kept) = (null, null);
        return "ended";
    }

    private static void Order(LightEvent when, Action<CommandBuffer, int> what)
    {
        for (int face = 0; face < Faces; face++)
        {
            var orders = new CommandBuffer { name = $"KyPAN lamp trial {face}" };
            what(orders, face);
            _lamp.AddCommandBuffer(when, orders, Passes[face]);
            Added.Add((when, orders));
        }

        ModLog.Verbose($"LampTestHooks.Order: {when}, {Added.Count} order(s)");
    }

    private static void TakeAway()
    {
        foreach ((LightEvent when, CommandBuffer orders) in Added)
        {
            if (_lamp != null)
            {
                _lamp.RemoveCommandBuffer(when, orders);
            }

            orders.Release();
        }

        ModLog.Verbose($"LampTestHooks.TakeAway: {Added.Count} order(s)");
        Added.Clear();
    }
}
