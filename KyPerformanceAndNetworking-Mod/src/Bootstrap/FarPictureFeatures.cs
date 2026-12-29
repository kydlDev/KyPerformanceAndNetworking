// FarPictureFeatures.cs - The features for what is drawn far away, and for pieces drawn as copies.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.FarView.Infrastructure;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Remains.Infrastructure;

namespace KyPerformanceAndNetworking.Bootstrap;

/// <summary>The features for what is drawn far away, and for pieces drawn as copies.</summary>
internal static class FarPictureFeatures
{
    internal static IFeature[] All()
    {
        IFeature[] all =
        {
            new KeptBlocksFeature(),
            new MeshOnlyFeature(),
            new EqualPiecesFeature(),
            new BuildViewFeature(),
            new ReadyFiguresFeature(),
            new LampShadowsFeature(),
            new FarViewFeature(),
            new CardCopiesFeature(),
            new DistantPlayersFeature(),
            new FarGroundFeature(),
            new SeedForestFeature(),
            new FightPosesFeature(),
            new RemainsFeature(),
            new FewNamesFeature(),
            new SimplerModelsFeature()
        };
        ModLog.Verbose($"FarPictureFeatures.All: returns {all.Length} feature(s)");
        return all;
    }
}
