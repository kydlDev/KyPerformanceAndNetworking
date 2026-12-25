// MistPacePatch.cs - Mist is made by time and not by frames (FIX-28).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Mist is made by time and not by frames (FIX-28).</summary>
[HarmonyPatch(typeof(MistEmitter), "Update")]
internal static class MistPacePatch
{
    private static readonly MistPace Pace = new();

    private static readonly Action<MistEmitter> PlaceOne =
        AccessTools.MethodDelegate<Action<MistEmitter>>(AccessTools.Method(typeof(MistEmitter), "PlaceOne"));

    internal static void Forget()
    {
        ModLog.Verbose($"MistPacePatch.Forget: at {Time.time:0.0}s");
        Pace.Clear();
    }

    internal static bool Prefix(MistEmitter __instance, bool ___m_emit, ref float ___m_placeTimer)
    {
        int looks = ___m_emit ? Pace.Looks(Time.frameCount, Time.timeAsDouble) : 0;
        try
        {
            for (int i = 0; i < looks; i++)
            {
                if (MistPace.Ready(ref ___m_placeTimer, __instance.m_interval))
                {
                    PlaceOne(__instance);
                }
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"MistPacePatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(DrawingFeature.Mist, ex);
        }

        DrawingFeature.Mist.Counter.Count(looks == 0);
        if (RuleLog.Due("MistPacePatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("MistPacePatch", RuleLog.DetailSeconds, $"MistPacePatch: {looks} look(s)");
        }

        return false;
    }
}
