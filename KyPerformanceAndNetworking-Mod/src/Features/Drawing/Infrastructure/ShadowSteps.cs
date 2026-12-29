// ShadowSteps.cs - Finds the simplest models of a piece that throw the same kind of shadow (REN-02).

using System;
using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Drawing.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Finds the simplest models of a piece that throw the same kind of shadow (REN-02).</summary>
internal static class ShadowSteps
{
    private static readonly List<Material> Now = new();

    /// <summary>Simple models for shadows, unless a test wants the old way.</summary>
    internal static bool Simple { get; set; } = true;

    /// <summary>Expected outcome: the number of the detail step for the shadow.</summary>
    /// <param name="steps">The detail steps of the piece.</param>
    /// <param name="drawn">The one that is drawn.</param>
    /// <param name="models">Those models of the piece that are joined.</param>
    internal static int Of(LOD[] steps, int drawn, List<MeshRenderer> models)
    {
        bool looks = Simple && drawn < steps.Length - 1;
        int result = looks ? ShadowStepRules.Of(drawn, Array.ConvertAll(steps, one => Casts(one, models))) : drawn;
        return RuleLog.Decision("ShadowSteps.Of", result);
    }

    // some simple models throw no shadow at all, such as those of iron floors: then a finer one has to
    private static bool Casts(LOD step, List<MeshRenderer> models)
    {
        int count = 0;
        bool all = true;
        for (int i = 0; all && i < step.renderers.Length; i++)
        {
            if (step.renderers[i] is MeshRenderer one && models.Contains(one))
            {
                count++;
                one.GetSharedMaterials(Now);
                all = one.shadowCastingMode == ShadowCastingMode.On && Now.TrueForAll(PieceMaterials.IsSolid);
            }
        }

        return RuleLog.Decision("ShadowSteps.Casts", all && count > 0);
    }
}
