// ReflectionPatch.cs - Reflections are drawn again only when something changed, and one side per frame (REN-12).

using System;
using HarmonyLib;
using KydlCore.Common;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Integrations.Harmony;

/// <summary>Reflections are drawn again only when something changed, and one side per frame (REN-12).</summary>
[HarmonyPatch(typeof(ReflectionUpdate), "Update")]
internal static class ReflectionPatch
{
    private const float Margin = 0.001f;
    private static readonly ReflectionNeed Need = new();
    private static ReflectionUpdate _changed;
    private static ReflectionProbeTimeSlicingMode _before;

    internal static void Forget()
    {
        ModLog.Verbose($"ReflectionPatch.Forget: changed={_changed != null}");
        Need.Clear();
        if (_changed != null)
        {
            _changed.m_probe1.timeSlicingMode = _before;
            _changed.m_probe2.timeSlicingMode = _before;
        }

        _changed = null;
    }

    internal static void Prefix(ReflectionUpdate __instance, ref float ___m_updateTimer)
    {
        try
        {
            if (_changed != __instance)
            {
                _changed = __instance;
                _before = __instance.m_probe1.timeSlicingMode;
                __instance.m_probe1.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                __instance.m_probe2.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            }

            if (___m_updateTimer + Time.deltaTime > __instance.m_interval)
            {
                Vector3 at = ZNet.instance.GetReferencePosition();
                string weather = EnvMan.instance.GetCurrentEnvironment()?.m_name ?? "";
                bool due = Need.IsDue(Time.timeAsDouble, (at.x, at.y, at.z), weather);
                if (due)
                {
                    Need.Taken(Time.timeAsDouble, (at.x, at.y, at.z), weather);
                }
                else
                {
                    // the picture that is there stays fully visible, and the game asks again in the next frame
                    ___m_updateTimer = __instance.m_interval - Time.deltaTime - Margin;
                }

                DrawingFeature.Reflections.Counter.Count(!due);
            }
        }
        catch (Exception ex)
        {
            ModLog.Warn($"ReflectionPatch: {ex.GetType().FullName}: {ex.Message}");
            FeatureBook.Fail(DrawingFeature.Reflections, ex);
        }

        if (RuleLog.Due("ReflectionPatch", RuleLog.DetailSeconds))
        {
            RuleLog.Every("ReflectionPatch", RuleLog.DetailSeconds, $"ReflectionPatch: picture is " +
                                                                    $"{___m_updateTimer:0.0}s old, was sliced " +
                                                                    $"{_before}");
        }
    }
}
