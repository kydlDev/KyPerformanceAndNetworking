// FigureLook.cs - How the parts of a figure are drawn, without the figure itself (CRW-03, CRW-10).

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace KyPerformanceAndNetworking.Features.Figures.Infrastructure;

/// <summary>How the parts of a figure are drawn, without the figure itself (CRW-03, CRW-10).</summary>
internal sealed class FigureLook
{
    internal FigureLook(IEnumerable<Renderer> models)
    {
        Parts = models.Select(one => new Part(one)).ToArray();
        RuleLog.Decision("FigureLook", Parts.Length);
    }

    internal Part[] Parts { get; }

    /// <summary>How one part is drawn.</summary>
    internal sealed class Part
    {
        internal Part(Renderer like)
        {
            Materials = like.sharedMaterials;
            Layer = like.gameObject.layer;
            Shadows = like.shadowCastingMode;
            Receives = like.receiveShadows;
            if (like.HasPropertyBlock())
            {
                Values = new MaterialPropertyBlock();
                like.GetPropertyBlock(Values);
            }

            RuleLog.Decision("FigureLook.Part", Materials.Length);
        }

        internal Material[] Materials { get; }

        internal int Layer { get; }

        internal ShadowCastingMode Shadows { get; }

        internal bool Receives { get; }

        /// <summary>Colours of its own, such as hair and skin; null without any.</summary>
        internal MaterialPropertyBlock Values { get; }
    }
}
