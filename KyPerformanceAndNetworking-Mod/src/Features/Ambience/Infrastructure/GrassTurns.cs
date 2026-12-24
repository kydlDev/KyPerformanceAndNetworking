// GrassTurns.cs - Grass grows again by time, the nearest first, and the old stays until the new is there (REN-10).

using System;
using System.Collections;
using System.Diagnostics;
using HarmonyLib;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>
///     Grass grows again by time, the nearest first, and the old stays until the new is there (REN-10). When ground
///     changes, or the ground edits of a zone arrive, the game makes all patches of it in one frame.
/// </summary>
internal static class GrassTurns
{
    private const double FrameMs = 3d;

    private static readonly Type Patch = AccessTools.Inner(typeof(ClutterSystem), "PatchData");
    private static readonly AccessTools.FieldRef<object, bool> Old = AccessTools.FieldRefAccess<bool>(Patch, "m_reset");

    private static readonly AccessTools.FieldRef<object, float> Age = AccessTools.FieldRefAccess<float>(Patch, "m_tim" +
        "er");

    private static readonly AccessTools.FieldRef<object, Vector3> Center =
        AccessTools.FieldRefAccess<Vector3>(Patch, "center");

    private static readonly Action<ClutterSystem, bool, Vector3> Generate =
        AccessTools.MethodDelegate<Action<ClutterSystem, bool, Vector3>>(AccessTools.Method(typeof(ClutterSystem),
            "GeneratePatches"));

    private static readonly Stopwatch Clock = new();
    private static int _made;
    private static bool _own;

    /// <summary>
    ///     Expected outcome: true when the patches were made here; false leaves it to the game, as behind a loading
    ///     screen.
    /// </summary>
    internal static bool TryTurns(ClutterSystem grass, IDictionary patches, Vector3 center)
    {
        bool own = !_own && !SpareTime.Loading;
        if (own)
        {
            KeepOld(patches, center, grass.m_distance);
            double budget = SpareTime.Grant(WorkPriority.Medium, FrameMs, false);
            _own = true;
            Clock.Restart();
            try
            {
                do
                {
                    _made = 0;
                    Generate(grass, false, center);
                } while (_made > 0 && Clock.Elapsed.TotalMilliseconds < budget);
            }
            finally
            {
                _own = false;
            }

            SpareTime.Spend(Clock.Elapsed.TotalMilliseconds);
            AmbienceFeature.Grass.Counter.Count(true);
        }

        if (RuleLog.Due("GrassTurns.TryTurns", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GrassTurns.TryTurns", RuleLog.DetailSeconds, $"GrassTurns.TryTurns: {patches.Count} " +
                                                                        $"patch(es), own={own}, took " +
                                                                        $"{Clock.Elapsed.TotalMilliseconds:0.0}ms");
        }

        return own;
    }

    /// <summary>A patch was made.</summary>
    internal static void Made()
    {
        _made++;

        if (RuleLog.Due("GrassTurns.Made", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GrassTurns.Made", RuleLog.DetailSeconds, $"GrassTurns.Made: {_made} made");
        }
    }

    // the game would take old patches away after two seconds, also when their turn has not come yet; what was left
    // behind gets no new grass and has to go
    private static void KeepOld(IDictionary patches, Vector3 center, float reach)
    {
        int old = 0;
        foreach (object patch in patches.Values)
        {
            if (Old(patch) && Utils.DistanceXZ(Center(patch), center) <= reach)
            {
                Age(patch) = 0f;
                old++;
            }
        }

        if (RuleLog.Due("GrassTurns.KeepOld", RuleLog.DetailSeconds))
        {
            RuleLog.Every("GrassTurns.KeepOld", RuleLog.DetailSeconds, $"GrassTurns.KeepOld: {old} of " +
                                                                       $"{patches.Count} wait for new grass");
        }
    }
}
