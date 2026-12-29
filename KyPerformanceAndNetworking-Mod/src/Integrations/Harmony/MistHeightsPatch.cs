// MistHeightsPatch.cs - The mist takes the heights of the ground from the map of the land (C08).

using HarmonyLib;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>
///     The mist takes the heights of the ground from the map of the land (C08). The game sends 20 rays from the sky ten
///     times a second to find the lowest ground around you. The same number of places is looked up here.
/// </summary>
[HarmonyPatch(typeof(ParticleMist), "FindMaxMistAlltitude")]
internal static class MistHeightsPatch
{
    private const int Places = 20;

    // what the game starts with, too
    private const float NoGround = 99999f;

    internal static bool Prefix(ParticleMist __instance, float testRange, ref float minMistHeight,
        ref float maxMistHeight)
    {
        Vector3 middle = __instance.transform.position;
        float sum = 0f;
        int known = 0;
        minMistHeight = NoGround;
        for (int i = 0; i < Places; i++)
        {
            Vector2 off = Random.insideUnitCircle * testRange;
            var place = new Vector3(middle.x + off.x, middle.y, middle.z + off.y);
            bool knows = Heightmap.GetHeight(place, out float ground);
            known += knows ? 1 : 0;
            float height = knows ? ground : middle.y;
            sum += height;
            minMistHeight = Mathf.Min(minMistHeight, height);
        }

        maxMistHeight = sum / Places + __instance.m_maxMistAltitude;
        bool byRays = known == 0;
        MistHeightsFeature.Heights.Counter.Count(!byRays);
        return RuleLog.Decision("MistHeightsPatch", byRays);
    }
}
