// GrassLists.cs - Lists of grass get their full length back when small lists are switched off (C09).

using System;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Ambience.Domain;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Lists of grass get their full length back when small lists are switched off (C09). The game itself never looks
///     at the length before it writes.
/// </summary>
internal static class GrassLists
{
    private static readonly AccessTools.FieldRef<InstanceRenderer, Matrix4x4[]> Plants =
        AccessTools.FieldRefAccess<InstanceRenderer, Matrix4x4[]>("m_instances");

    internal static void GrowAll()
    {
        InstanceRenderer[] all = Resources.FindObjectsOfTypeAll<InstanceRenderer>();
        foreach (InstanceRenderer one in all)
        {
            ref Matrix4x4[] plants = ref Plants(one);
            if (plants != null && plants.Length < GrassRoom.Most)
            {
                Array.Resize(ref plants, GrassRoom.Most);
            }
        }

        RuleLog.Verbose($"GrassLists.GrowAll: lists={all.Length}");
    }
}
