// ModInstaller.cs - The start and the end of the mod: its page in the F6 menu and its features.

using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KydlCore.Common;
using KydlCore.Core;
using KydlCore.Features.Hub.Contracts;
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

/// <summary>
///     Starts and stops the mod: its settings tab in the F6 menu and its features. How that works is KydlCore's
///     KyModInstaller, which also has what a feature needs: Commands, Clock and Trace. A new feature = one line in
///     CreateFeatures.
/// </summary>
internal sealed class ModInstaller : KyModInstaller
{
    private const int SettingsPlace = 100; // the last tab

    internal ModInstaller(ConfigFile config) : base(Plugin.ModGuid, Plugin.ModName, config)
    {
        ModLog.Verbose($"ModInstaller: made for {Title}");
    }

    /// The running installer; null before Awake and after unload.
    internal static ModInstaller Current => Find<ModInstaller>();

    /// <inheritdoc />
    protected override int SettingsOrder => SettingsPlace;

    /// <inheritdoc />
    protected override IEnumerable<IFeature> CreateFeatures()
    {
        IFeature[] features =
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
            new MotionFeature(),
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
            new KeepFrameRateFeature(),
            new PanelsFeature(),
            new FixesFeature(),
            new LoadingFeature(),
            new PortalFeature(),
            new SlowFramesFeature(),
            new SlowCausesFeature(),
            new SavingFeature(),
            new SaveCopyFeature(),
            new QuietSaveFeature(),
            new MissingModsFeature(),
            new MemoryFeature(),
            new MemoryReserveFeature(),
            new StationsFeature(),
            new AmbienceFeature()
        };
        features = features.Concat(GameplayFeature.All()).ToArray();
        ModLog.Verbose($"ModInstaller.CreateFeatures: returns {features.Length} feature(s)");
        return features;
    }
}
