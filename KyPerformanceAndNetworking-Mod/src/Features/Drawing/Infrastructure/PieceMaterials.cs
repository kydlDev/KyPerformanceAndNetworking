// PieceMaterials.cs - Which materials may be drawn in one go, and which throw the same shadow (REN-01).

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Which materials may be drawn in one go, and which throw the same shadow (REN-01).</summary>
internal static class PieceMaterials
{
    private const string PlainShader = "Standard";
    private const string OwnPlace = "_TriplanarLocalPos";
    private const string Holes = "_ALPHATEST_ON";
    private const string Moves = "_VALUENOISEVERTEX_ON";
    private const string Sides = "_Cull";
    private const float BackHidden = 2f;

    // none of them moves a corner or looks at the place of its own model; lanterns and braziers use the engine's own
    private static readonly string[] Shaders = { "Custom/Piece", PlainShader, "Standard TwoSided" };

    private static readonly Dictionary<Material, bool> Joined = new();
    private static readonly Dictionary<Material, bool> Solid = new();

    // a pattern that starts at the piece's own corner would start at the block's corner
    internal static bool IsPieceMaterial(Material material)
    {
        bool result = false;
        if (material != null && !Joined.TryGetValue(material, out result))
        {
            result = Shaders.Contains(material.shader.name) &&
                     material.renderQueue <= (int)RenderQueue.GeometryLast &&
                     (!material.HasProperty(OwnPlace) || material.GetFloat(OwnPlace) <= 0f);
            Joined[material] = result;
        }

        return RuleLog.Decision("PieceMaterials.IsPieceMaterial", result);
    }

    /// <summary>
    ///     Is its shadow the same as that of any other solid material? Not with holes, with a thin sheet that is seen
    ///     from both sides, or when the shader moves the corners.
    /// </summary>
    internal static bool IsSolid(Material material)
    {
        if (!Solid.TryGetValue(material, out bool result))
        {
            result = !material.IsKeywordEnabled(Holes) && !material.IsKeywordEnabled(Moves) &&
                     (material.HasProperty(Sides)
                         ? Mathf.Approximately(material.GetFloat(Sides), BackHidden)
                         : material.shader.name == PlainShader);
            Solid[material] = result;
        }

        return RuleLog.Decision("PieceMaterials.IsSolid", result);
    }

    internal static void Forget()
    {
        RuleLog.Verbose($"PieceMaterials.Forget: {Joined.Count} material(s)");
        Joined.Clear();
        Solid.Clear();
    }
}
