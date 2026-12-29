// FullTexturesFeature.cs - Materials that look for holes in a texture without any are drawn as solid (REN-24). Off
// until it is proven.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>
///     Materials that look for holes in a texture without any are drawn as solid (REN-24). Off until it is proven.
/// </summary>
internal sealed class FullTexturesFeature : IFeature
{
    internal const string FeatureId = "full-textures";
    private readonly FeatureGroup _group;

    internal FullTexturesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => DrawingSettings.DrawFullTexturesSolid, Solid);
        ModLog.Verbose($"FullTexturesFeature: made, id={Id}");
    }

    /// <summary>REN-24: has a switch of its own.</summary>
    internal static FeatureUnit Solid { get; } = FeatureUnits.Make("REN-24", FullTextures.Forget,
        new ListenerPart("FullTextures", () => FeatureBook.Listen(FullTextures.Round),
            () => FeatureBook.Quit(FullTextures.Round)));

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FullTexturesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FullTexturesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FullTexturesFeature.Stop", _group.Stop());
    }
}
