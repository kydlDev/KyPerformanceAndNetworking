// TrialFeatures.cs - Features with a switch of their own that wait for their proof.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Features.Ambience.Infrastructure;
using KyPerformanceAndNetworking.Features.Fixes.Infrastructure;
using KyPerformanceAndNetworking.Features.GameStart.Infrastructure;
using KyPerformanceAndNetworking.Features.Land.Infrastructure;
using KyPerformanceAndNetworking.Features.Loading.Infrastructure;
using KyPerformanceAndNetworking.Features.LogLines.Infrastructure;
using KyPerformanceAndNetworking.Features.Motion.Infrastructure;

namespace KyPerformanceAndNetworking.Bootstrap;

/// <summary>Features with a switch of their own that wait for their proof.</summary>
internal static class TrialFeatures
{
    internal static IFeature[] All()
    {
        IFeature[] all =
        {
            new QueuedLogFeature(),
            new KeptMapsFeature(),
            new KeptFieldsFeature(),
            new LampChecksFeature(),
            new FileWatchFeature(),
            new SmallGrassFeature(),
            new ClosedChestsFeature(),
            new EvenBordersFeature(),
            new GroundFollowFeature(),
            new EasyGuessesFeature()
        };
        ModLog.Verbose($"TrialFeatures.All: returns {all.Length} feature(s)");
        return all;
    }
}
