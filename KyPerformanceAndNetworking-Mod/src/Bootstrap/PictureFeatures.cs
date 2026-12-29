// PictureFeatures.cs - The features for what is drawn.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.FarView.Infrastructure;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Features.Remains.Infrastructure;

namespace KyPerformanceAndNetworking.Bootstrap;

/// <summary>The features for what is drawn.</summary>
internal static class PictureFeatures
{
    internal static IFeature[] All()
    {
        IFeature[] all =
        {
            new DrawingFeature(),
            new SmallShadowsFeature(),
            new EqualThingsFeature(),
            new TinyThingsFeature(),
            new MistFeature(),
            new FarFiguresFeature(),
            new SignTextsFeature(),
            new EarlyFrameFeature(),
            new HiddenThingsFeature(),
            new ThinSmokeFeature(),
            new SharedFlamesFeature(),
            new HouseRainFeature(),
            new HouseHazeFeature(),
            new StormHazeFeature(),
            new FogEdgeFeature(),
            new DryHousesFeature(),
            new ShelterFeature(),
            new PlantGlowFeature(),
            new KeptBlocksFeature(),
            new SharedWaterFeature(),
            new FullTexturesFeature(),
            new MistHeightsFeature(),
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
            new SimplerModelsFeature(),
            new CrowdedFiresFeature(),
            new FastLaneFeature(),
            new FarParticlesFeature(),
            new KeepFrameRateFeature()
        };
        ModLog.Verbose($"PictureFeatures.All: returns {all.Length} feature(s)");
        return all;
    }
}
