// PictureFeatures.cs - The features for what is drawn.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Buildings.Infrastructure;
using KyPerformanceAndNetworking.Features.CreatureOwners.Infrastructure;
using KyPerformanceAndNetworking.Features.Creatures.Infrastructure;
using KyPerformanceAndNetworking.Features.Drawing.Infrastructure;
using KyPerformanceAndNetworking.Features.Figures.Infrastructure;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;
using KyPerformanceAndNetworking.Features.Gameplay.Infrastructure;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using KyPerformanceAndNetworking.Features.LogLines.Infrastructure;
using KyPerformanceAndNetworking.Features.MassActions.Infrastructure;
using KyPerformanceAndNetworking.Features.Memory.Infrastructure;
using KyPerformanceAndNetworking.Features.Mining.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;
using KyPerformanceAndNetworking.Features.Movement.Infrastructure;
using KyPerformanceAndNetworking.Features.Networking.Infrastructure;
using KyPerformanceAndNetworking.Features.Panels.Infrastructure;
using KyPerformanceAndNetworking.Features.Saving.Infrastructure;
using KyPerformanceAndNetworking.Features.SlowFrames.Infrastructure;
using KyPerformanceAndNetworking.Features.Stations.Infrastructure;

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
            new PlantGlowFeature(),
            new FastLaneFeature(),
            new FarParticlesFeature(),
            new KeepFrameRateFeature()
        };
        ModLog.Verbose($"PictureFeatures.All: returns {all.Length} feature(s)");
        return all;
    }
}
