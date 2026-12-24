// FarParticlesFeature.cs - Particles that are a small spot far away rest (BIO-03). Off until its look is approved.

using KydlCore.Common;
using KydlCore.Core;
using KyPerformanceAndNetworking.Configuration;
using KyPerformanceAndNetworking.Features.Foundation.Infrastructure;

namespace KyPerformanceAndNetworking.Features.Drawing.Infrastructure;

/// <summary>Particles that are a small spot far away rest (BIO-03). Off until its look is approved.</summary>
internal sealed class FarParticlesFeature : IFeature
{
    internal const string FeatureId = "far-particles";
    private readonly FeatureGroup _group;

    internal FarParticlesFeature()
    {
        _group = new FeatureGroup(FeatureId, () => ModSettings.FewerFarParticles, DrawingFeature.ParticlesFar);
        ModLog.Verbose($"FarParticlesFeature: made, id={Id}");
    }

    public string Id => FeatureId;

    public bool IsEnabled()
    {
        return RuleLog.Decision("FarParticlesFeature.IsEnabled", _group.IsEnabled());
    }

    public bool Start()
    {
        return RuleLog.Decision("FarParticlesFeature.Start", _group.Start());
    }

    public bool Stop()
    {
        return RuleLog.Decision("FarParticlesFeature.Stop", _group.Stop());
    }
}
