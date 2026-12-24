// AmbienceFeature.cs - Sounds and lights that nobody hears or sees cost nothing (SIM-20).

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Application;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Ambience.Infrastructure;

/// <summary>Sounds and lights that nobody hears or sees cost nothing (SIM-20).</summary>
internal sealed class AmbienceFeature : IFeature
{
    internal const string FeatureId = "ambience";
    private readonly FeatureGroup _group;

    internal AmbienceFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.LighterLightsAndSounds, Sounds);
        ModLog.Verbose($"AmbienceFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled() => _group.IsEnabled();

    public bool Start() => _group.Start();

    public bool Stop() => _group.Stop();

    /// <summary>SIM-20: sounds out of hearing.</summary>
    internal static FeatureUnit Sounds { get; } = FeatureUnits.Make("SIM-20", FarSounds.Forget,
        new ListenerPart("FarSounds", () => FeatureBook.Ticked += FarSounds.Look,
            () => FeatureBook.Ticked -= FarSounds.Look));
}
