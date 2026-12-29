// SharedWater.cs - Tiles of water that look the same share one material (REN-25).

using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Tiles of water that look the same share one material (REN-25). The game makes a copy for every tile and sets the
///     time of the waves on each of them in every frame. Open sea is the same everywhere, so one copy is enough.
/// </summary>
internal static class SharedWater
{
    private const float RoundSeconds = 1f;
    private const string CopyMark = "(Instance)";
    private static readonly int WaveTime = Shader.PropertyToID("_WaterTime");

    private static readonly AccessTools.FieldRef<WaterVolume, float[]> Depths =
        AccessTools.FieldRefAccess<WaterVolume, float[]>("m_normalizedDepth");

    private static readonly AccessTools.FieldRef<float> Clock =
        AccessTools.StaticFieldRefAccess<float>(AccessTools.Field(typeof(WaterVolume), "s_waterTime"));

    private static readonly Dictionary<string, Material> Kinds = new();
    private static readonly Dictionary<MeshRenderer, (Material Own, string Kind)> Ours = new();
    private static float _next;
    private static int _frame = -1;

    internal static void Round(float now)
    {
        bool due = now >= _next || now < _next - RoundSeconds;
        if (due)
        {
            _next = now + RoundSeconds;
            Sweep();
            foreach (WaterVolume water in WaterVolume.Instances)
            {
                Take(water);
            }
        }

        if (RuleLog.Due("SharedWater.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SharedWater.Round", RuleLog.DetailSeconds,
                $"SharedWater.Round: {Ours.Count} tile(s) with {Kinds.Count} material(s), due={due}");
        }
    }

    /// <summary>Sets the time of the waves for all of ours, once in a frame. Is this tile one of them?</summary>
    internal static bool Moves(WaterVolume water)
    {
        bool ours = water.m_waterSurface != null && Ours.ContainsKey(water.m_waterSurface);
        if (ours && _frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            foreach (Material one in Kinds.Values)
            {
                one.SetFloat(WaveTime, Clock());
            }
        }

        return RuleLog.Decision("SharedWater.Moves", ours);
    }

    internal static void Forget()
    {
        ModLog.Verbose($"SharedWater.Forget: {Ours.Count} tile(s) get their own material back");
        foreach (KeyValuePair<MeshRenderer, (Material Own, string Kind)> one in Ours)
        {
            if (one.Key != null && one.Value.Own != null)
            {
                one.Key.sharedMaterial = one.Value.Own;
            }
        }

        foreach (Material one in Kinds.Values)
        {
            Object.Destroy(one);
        }

        Ours.Clear();
        Kinds.Clear();
    }

    // water with a depth of its own, and a tile that the game has not made ready yet, is left alone
    private static void Take(WaterVolume water)
    {
        MeshRenderer picture = water.m_waterSurface;
        Material own = picture == null || Ours.ContainsKey(picture) ? null : picture.sharedMaterial;
        bool takes = own != null && water.m_heightmap != null && water.m_forceDepth < 0f && own.name.EndsWith(CopyMark);
        if (takes)
        {
            string kind = WaterKind.Of(own.name, Depths(water), water.m_useGlobalWind);
            if (!Kinds.TryGetValue(kind, out Material shared))
            {
                shared = new Material(own) { name = "KyPerformance water" };
                Kinds[kind] = shared;
            }

            Ours[picture] = (own, kind);
            picture.sharedMaterial = shared;
        }

        if (RuleLog.Due("SharedWater.Take", RuleLog.DetailSeconds))
        {
            RuleLog.Every("SharedWater.Take", RuleLog.DetailSeconds, $"SharedWater.Take: takes={takes}");
        }
    }

    // tiles that are gone, and materials that nobody uses any more
    private static void Sweep()
    {
        var gone = Ours.Keys.Where(one => one == null).ToList();
        gone.ForEach(one => Ours.Remove(one));
        if (gone.Count > 0)
        {
            HashSet<string> used = new(Ours.Values.Select(one => one.Kind));
            foreach (string kind in Kinds.Keys.Where(one => !used.Contains(one)).ToList())
            {
                Object.Destroy(Kinds[kind]);
                Kinds.Remove(kind);
            }
        }

        RuleLog.Verbose($"SharedWater.Sweep: {gone.Count} tile(s) gone, {Kinds.Count} material(s) left");
    }
}
