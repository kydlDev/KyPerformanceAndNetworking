// LowWater.cs - Water is only drawn where it can be seen, and lit only by lamps that reach it (REN-31).

using System.Collections.Generic;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Water is only drawn where it can be seen, and lit only by lamps that reach it (REN-31). Below every piece of
///     land lies a piece of water. It is left out while all the ground is above it, and shown at once when somebody
///     digs down to it. The box of the others is as high as their waves can be. Swimming and ships ask the water
///     itself, not its picture, so they notice nothing.
/// </summary>
internal static class LowWater
{
    // every piece is looked at again after so many seconds, a few in each frame
    private const float RoundSeconds = 1f;

    private static readonly AccessTools.FieldRef<Heightmap, List<float>> Heights =
        AccessTools.FieldRefAccess<Heightmap, List<float>>("m_heights");

    private static readonly HashSet<MeshRenderer> Ours = new();
    private static int _next;

    internal static void Round(float now)
    {
        List<WaterVolume> all = WaterVolume.Instances;
        int turns = Mathf.Min(all.Count, Mathf.CeilToInt(all.Count * Time.unscaledDeltaTime / RoundSeconds));
        for (int i = 0; i < turns; i++)
        {
            _next = _next + 1 < all.Count ? _next + 1 : 0;
            Look(all[_next]);
        }

        if (RuleLog.Due("LowWater.Round", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LowWater.Round", RuleLog.DetailSeconds, $"LowWater.Round: {turns} of {all.Count} piece(s) " +
                                                                   $"at {now:0}s, {Ours.Count} ours");
        }
    }

    internal static void Forget()
    {
        ModLog.Verbose($"LowWater.Forget: {Ours.Count} piece(s) as in the game");
        foreach (MeshRenderer picture in Ours)
        {
            if (picture != null)
            {
                HideBook.Set(picture, HideBook.UnderGround, false);
                picture.ResetBounds();
            }
        }

        Ours.Clear();
        _next = 0;
    }

    // water with a depth of its own, such as in a place made by hand, is left alone
    private static void Look(WaterVolume water)
    {
        MeshRenderer picture = water.m_waterSurface;
        bool knows = picture != null && water.m_heightmap != null && water.m_forceDepth < 0f;
        bool buried = false;
        if (knows)
        {
            float level = water.transform.position.y + water.m_surfaceOffset;
            (float up, float down) = WaterBox.Waves(water.m_heightmap.GetOceanDepth());
            buried = WaterBox.IsBuried(Heights(water.m_heightmap), water.m_heightmap.transform.position.y, level, up);
            HideBook.Set(picture, HideBook.UnderGround, buried);
            if (Ours.Add(picture))
            {
                Shrink(picture, level, up, down);
            }
        }

        DrawingFeature.Water.Counter.Count(buried);
        if (RuleLog.Due("LowWater.Look", RuleLog.DetailSeconds))
        {
            RuleLog.Every("LowWater.Look", RuleLog.DetailSeconds, $"LowWater.Look: knows={knows}, buried={buried}");
        }
    }

    // never larger than the game's own box
    private static void Shrink(MeshRenderer picture, float level, float up, float down)
    {
        Bounds box = picture.bounds;
        float top = Mathf.Min(box.max.y, level + up);
        float bottom = Mathf.Max(box.min.y, level - down);
        bool fits = top > bottom;
        ModLog.Verbose($"LowWater.Shrink: {box.min.y:0} to {box.max.y:0} becomes {bottom:0} to {top:0}, fits={fits}");
        if (fits)
        {
            box.SetMinMax(new Vector3(box.min.x, bottom, box.min.z), new Vector3(box.max.x, top, box.max.z));
            picture.bounds = box;
        }
    }
}
