// WorldFeatures.cs - The features for networking, buildings, creatures and movement.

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

/// <summary>The features for networking, buildings, creatures and movement.</summary>
internal static class WorldFeatures
{
    internal static IFeature[] All()
    {
        IFeature[] all =
        {
            new FoundationFeature(),
            new LogLinesFeature(),
            new GameStartFeature(),
            new ForeignStepsFeature(),
            new NetworkingFeature(),
            new CreatureOwnersFeature(),
            new BuildingsFeature(),
            new CreaturesFeature(),
            new FiguresFeature(),
            new MovementFeature(),
            new MiningFeature(),
            new MassActionsFeature(),
            new MotionFeature()
        };
        ModLog.Verbose($"WorldFeatures.All: returns {all.Length} feature(s)");
        return all;
    }
}
