// GrassSetPatch.cs - A list of grass that is filled at once has room for all of it (C09).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>A list of grass that is filled at once has room for all of it (C09).</summary>
[HarmonyPatch(typeof(InstanceRenderer), "Resize")]
internal static class GrassSetPatch
{
    internal static void Prefix(ref Matrix4x4[] ___m_instances, int instances)
    {
        bool small = instances > ___m_instances.Length;
        if (small)
        {
            Array.Resize(ref ___m_instances, GrassRoom.For(___m_instances.Length, instances));
        }

        RuleLog.Decision("GrassSetPatch", small);
    }
}
