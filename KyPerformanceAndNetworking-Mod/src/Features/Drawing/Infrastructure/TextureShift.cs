// TextureShift.cs - What did the game change on this one model, besides its material? (REN-02)

using System;
using UnityEngine;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     What did the game change on this one model, besides its material (REN-02)? Each stone of the Ashlands has its
///     texture moved by another distance, so that no two look the same. A joined model keeps that, because the distance
///     goes into its points. Anything else, like a red mark or snow, keeps the piece single.
/// </summary>
internal static class TextureShift
{
    private static readonly int Moved = Shader.PropertyToID("_UVOffset");
    private static readonly int Ash = Shader.PropertyToID("_TakingAshlandsDamage");

    private static readonly int[] Others = Array.ConvertAll(new[]
    {
        "_Color", "_EmissionColor", "_SnowLevel", "_SnowCover", "_RippleDistance", "_ValueNoise", "_Style"
    }, Shader.PropertyToID);

    private static MaterialPropertyBlock _values;

    /// <summary>
    ///     Expected outcome: true when nothing was changed but the place of the texture. Ash that burns no more is
    ///     nothing too.
    /// </summary>
    internal static bool IsAll(Renderer part, out Vector2 shift)
    {
        shift = Vector2.zero;
        bool all = true;
        if (part.HasPropertyBlock())
        {
            _values ??= new MaterialPropertyBlock();
            part.GetPropertyBlock(_values);
            bool moved = _values.HasVector(Moved);
            bool ash = _values.HasFloat(Ash);
            all = (moved || ash) && (!ash || _values.GetFloat(Ash) <= 0f) &&
                  !Array.Exists(Others, id => _values.HasProperty(id));
            if (all && moved)
            {
                shift = _values.GetVector(Moved);
            }
        }

        if (RuleLog.Due("TextureShift.IsAll", RuleLog.DetailSeconds))
        {
            RuleLog.Every("TextureShift.IsAll", RuleLog.DetailSeconds, $"TextureShift.IsAll: {part.name}, shift " +
                                                                       $"{shift}, returns {all}");
        }

        return all;
    }

    /// <summary>Is a moved texture the same as moved points? Not when the material makes the texture larger.</summary>
    internal static bool IsPlain(Material material)
    {
        return RuleLog.Decision("TextureShift.IsPlain", material != null && material.mainTextureScale == Vector2.one);
    }
}
