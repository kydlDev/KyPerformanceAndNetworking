// GrassAddPatch.cs - A list of grass grows when it is full (C09).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A list of grass grows when it is full (C09).</summary>
[HarmonyPatch(typeof(InstanceRenderer), nameof(InstanceRenderer.AddInstance), typeof(Matrix4x4))]
internal static class GrassAddPatch
{
    internal static void Prefix(ref Matrix4x4[] ___m_instances, int ___m_instanceCount)
    {
        bool full = ___m_instanceCount >= ___m_instances.Length;
        if (full)
        {
            Array.Resize(ref ___m_instances, GrassRoom.For(___m_instances.Length, ___m_instanceCount + 1));
        }

        SmallGrassFeature.Lists.Counter.Count(full);
        RuleLog.Decision("GrassAddPatch", full);
    }
}
